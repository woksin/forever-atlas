using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Market.Watchlist.RemovingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Watchlist.BulkEditing;

/// <summary>What a bulk edit does to the selected wanted items.</summary>
public enum WantedBulkAction
{
    /// <summary>Gives the items to another character.</summary>
    Move = 1,

    /// <summary>Takes the items off their owners' lists.</summary>
    Remove = 2
}

/// <summary>One wanted item of a bulk edit.</summary>
/// <param name="OwnerId">The character who wants the item.</param>
/// <param name="ItemId">The wanted item.</param>
public record WantedBulkRow(CharacterId OwnerId, int ItemId);

/// <summary>
/// Moves the selected wanted items to one character, or removes them, as one undoable action. Every row is decided
/// first; the facts are then appended together on the workspace stream, followed by the marker that makes them one group.
/// </summary>
/// <param name="WorkspaceId">The workspace of the wanted list.</param>
/// <param name="Action">What to do with the selected items.</param>
/// <param name="Wanted">The selected items.</param>
/// <param name="CharacterId">The character the items move to; not used when removing.</param>
[Command]
public record ApplyWantedBulkEdit(
    WorkspaceId WorkspaceId, WantedBulkAction Action, IEnumerable<WantedBulkRow>? Wanted, CharacterId? CharacterId = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        WorkspaceContents? workspace, WantedList? list, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false }) return Missing("Workspace");

        var move = Action == WantedBulkAction.Move;
        WantedBulkRow[] rows = [.. Wanted ?? []];
        if (list is null || list.Id != WorkspaceId) return Missing("Wanted item");

        var reads = new WantedBulkEditDependencies(pipeline, cancellationToken);
        if (move && !await IsMember(CharacterId, workspace, reads)) return Missing("Character");

        var target = move ? CharacterId : null;
        var movedItems = new HashSet<int>();
        List<EventForEventSourceId> events = [];
        foreach (var row in rows)
        {
            if (!workspace.CharacterIds.Contains(row.OwnerId.Value)) return Missing("Wanted item");
            var item = list.Items.FirstOrDefault(item => item.Matches(row.OwnerId, row.ItemId));
            if (item is null) return Missing("Wanted item");
            if (row.OwnerId == target) continue;
            events.Add(new(WorkspaceId, new WantedItemRemoved(row.OwnerId, row.ItemId)));
            if (target is not null && await Move(item, target, list, movedItems, reads, events) is { } problem) return problem;
        }

        return Record(events);
    }

    // An item moves once, to a character who does not already want it, and only while the catalog still has it.
    async Task<ValidationResult?> Move(WantedItem item, CharacterId target, WantedList list, HashSet<int> movedItems,
        WantedBulkEditDependencies reads, List<EventForEventSourceId> events)
    {
        if (!movedItems.Add(item.ItemId) || list.Items.Any(other => other.Matches(target, item.ItemId)))
            return ValidationResult.Error("The destination already has this wanted item.", [nameof(Wanted)]);
        if (!await reads.IsObservedItem(WorkspaceId, item.ItemId)) return Missing("Observed item");
        events.Add(new(WorkspaceId, new WantedItemSet(target, item.ItemId, item.TargetCopper, item.Note)));
        return null;
    }

    // The facts and the marker that names them are all on the workspace stream.
    Result<IEnumerable<EventForEventSourceId>, ValidationResult> Record(List<EventForEventSourceId> events)
    {
        if (events.Count == 0) return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);
        if (events.Count > UndoChanges.MaximumChanges) return InvalidSelection();

        var group = Guid.NewGuid();
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
        [
            .. events.Select(entry => entry with { Tags = [BulkEditRecorded.TagFor(group)] }),
            new(WorkspaceId, new BulkEditRecorded(group, events.Count, []))
        ]);
    }

    // A character the workspace does not index is refused before any protected read.
    async Task<bool> IsMember(CharacterId? id, WorkspaceContents workspace, WantedBulkEditDependencies reads) =>
        id is not null && workspace.CharacterIds.Contains(id.Value) && await reads.CharacterAt(id) is { RetiredAt: null } character &&
        character.WorkspaceId == WorkspaceId;

    // A move writes two facts per item, so it takes half as many rows.
    internal static bool ValidSelection(WantedBulkRow[] rows, bool move) =>
        rows.Length > 0 && rows.Length <= UndoChanges.MaximumChanges / (move ? 2 : 1) &&
        rows.All(row => row?.OwnerId is not null && row.OwnerId.Value != Guid.Empty && row.ItemId > 0) &&
        rows.Distinct().Count() == rows.Length;

    static ValidationResult InvalidSelection() => ValidationResult.Error("Choose a valid bulk edit of up to 25 changes.", [nameof(Action)]);

    static ValidationResult Missing(string type) => ValidationResult.Error($"{type} not found in this workspace.", [nameof(WorkspaceId)]);
}

public class ApplyWantedBulkEditValidator : CommandValidator<ApplyWantedBulkEdit>
{
    public ApplyWantedBulkEditValidator()
    {
        RuleFor(command => command.Action).Must((command, action) => action is (WantedBulkAction.Move or WantedBulkAction.Remove) &&
            ApplyWantedBulkEdit.ValidSelection([.. command.Wanted ?? []], action == WantedBulkAction.Move))
            .WithMessage("Choose a valid bulk edit of up to 25 changes.");
    }
}

/// <summary>Reads each selected dependency when needed in the bulk edit's protected command unit.</summary>
/// <param name="pipeline">The command pipeline the reads run in.</param>
/// <param name="cancellationToken">The cancellation of the command.</param>
internal sealed class WantedBulkEditDependencies(ICommandPipeline pipeline, CancellationToken cancellationToken)
{
    internal Task<bool> IsObservedItem(WorkspaceId workspace, int itemId) =>
        CheckObservedItem.IsObserved(workspace, itemId, pipeline, cancellationToken);

    internal async Task<CharacterDetail?> CharacterAt(CharacterId source)
    {
        RequireProtection();
        var read = await pipeline.Execute<WantedBulkEditSnapshot>(new ReadWantedBulkEditCharacter(source), cancellationToken);
        if (!read.IsSuccess)
            throw new WantedBulkEditDependencyReadFailed(read);

        var snapshot = read.Response ?? throw new WantedBulkEditDependencyReadFailed(
            CommandResult.Error(read.CorrelationId, "The bulk edit dependency read did not return a snapshot."));
        return snapshot.Value;
    }

    // The parent and each child resolve their own effective read-protection mode.
    internal static void RequireProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }
    }
}

// A successful protected read can find no row; a missing envelope is a pipeline failure.
internal sealed record WantedBulkEditSnapshot(CharacterDetail? Value);

[Command, ProtocolOnly]
internal sealed record ReadWantedBulkEditCharacter(CharacterId CharacterSource)
{
    public WantedBulkEditSnapshot Handle([LookUpBy(nameof(CharacterSource))] CharacterDetail? character)
    {
        WantedBulkEditDependencies.RequireProtection();
        return new(character);
    }
}

internal sealed class WantedBulkEditDependencyReadFailed(CommandResult result) : Exception("The bulk edit dependency read failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class WantedBulkEditDependencyReadFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as WantedBulkEditDependencyReadFailed)?.Result;
        return result is not null;
    }
}
