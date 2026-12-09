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
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace;
using RestockProfile = ForeverAtlas.Inventory.Restock.Listing.RestockProfile;

namespace ForeverAtlas.Inventory.Restock.BulkEditing;

/// <summary>One restock profile of a bulk edit.</summary>
/// <param name="CharacterId">The character the profile belongs to.</param>
/// <param name="Before">The targets the player saw in the preview; empty when the character had no profile.</param>
/// <param name="After">The targets the profile holds after the edit; empty clears it.</param>
public record RestockBulkProfile(CharacterId CharacterId, RestockTargetInput[] Before, RestockTargetInput[] After);

/// <summary>
/// Replaces the restock profiles of the selected characters as one undoable action. Every profile is decided first; the
/// saves are then appended together, each on its profile's stream, followed by the marker that makes them one group.
/// </summary>
[Command]
public record ApplyRestockBulkEdit(WorkspaceId WorkspaceId, IEnumerable<RestockBulkProfile>? Profiles) : ICanProvideEventSourceId
{
    // The member every bulk edit names for a selection it refuses; kept so the refusal reads as it always has.
    internal const string SelectionMember = "Action";

    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        WorkspaceContents? workspace, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false }) return Missing("Workspace");

        RestockBulkProfile[] rows = [.. Profiles ?? []];
        var reads = new RestockBulkEditDependencies(pipeline, cancellationToken);
        List<EventForEventSourceId> events = [];
        foreach (var row in rows)
        {
            var (problem, saved) = await DecideRow(row, workspace, reads);
            if (problem is not null) return problem;
            if (saved is not null) events.Add(saved);
        }

        return Record(events);
    }

    // Check the character and then the profile the preview was made from.
    async Task<(ValidationResult? Problem, EventForEventSourceId? Saved)> DecideRow(
        RestockBulkProfile row, WorkspaceContents workspace, RestockBulkEditDependencies reads)
    {
        var owner = row.CharacterId;
        if (!await IsMember(owner, workspace, reads)) return (Missing("Character"), null);

        var id = RestockProfileId.For(WorkspaceId, owner);
        var current = await reads.ProfileAt(id);
        if (current is not null && !IsProfileOf(current, owner)) return (Missing("Restock profile"), null);
        if (Decide(row, current?.Items ?? [], out var after) is { } problem) return (problem, null);
        return (null, after is null ? null : new EventForEventSourceId(id, new RestockProfileSaved(WorkspaceId, owner, after)));
    }

    bool IsProfileOf(RestockProfile profile, CharacterId owner) => profile.WorkspaceId == WorkspaceId && profile.CharacterId == owner;

    // A profile that already holds the targets asked for leaves no fact.
    static ValidationResult? Decide(RestockBulkProfile row, RestockTarget[] before, out RestockTarget[]? after)
    {
        after = null;
        if (!before.OrderBy(item => item.ItemId).SequenceEqual(row.Before.Select(item => item.ToTarget()).OrderBy(item => item.ItemId)))
            return ValidationResult.Error("A restock profile changed after the preview. Open a new preview.", [nameof(Profiles)]);

        var asked = row.After.Select(item => item.ToTarget()).ToArray();
        if (!before.SequenceEqual(asked)) after = asked;
        return null;
    }

    // The facts are on the profiles' own streams; the marker on the workspace stream names them.
    Result<IEnumerable<EventForEventSourceId>, ValidationResult> Record(List<EventForEventSourceId> events)
    {
        if (events.Count == 0) return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);
        if (events.Count > UndoChanges.MaximumChanges) return InvalidSelection();

        var group = Guid.NewGuid();
        var streams = events.Select(entry => Guid.Parse(entry.EventSourceId.Value)).Where(id => id != WorkspaceId.Value).Distinct().ToArray();
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
        [
            .. events.Select(entry => entry with { Tags = [BulkEditRecorded.TagFor(group)] }),
            new(WorkspaceId, new BulkEditRecorded(group, events.Count, streams))
        ]);
    }

    // A character the workspace does not index is refused before any protected read.
    async Task<bool> IsMember(CharacterId id, WorkspaceContents workspace, RestockBulkEditDependencies reads) =>
        workspace.CharacterIds.Contains(id.Value) && await reads.CharacterAt(id) is { RetiredAt: null } character &&
        character.WorkspaceId == WorkspaceId;

    static ValidationResult InvalidSelection() => ValidationResult.Error("Choose a valid bulk edit of up to 25 changes.", [SelectionMember]);

    static ValidationResult Missing(string type) => ValidationResult.Error($"{type} not found in this workspace.", [nameof(WorkspaceId)]);
}

public class ApplyRestockBulkEditValidator : CommandValidator<ApplyRestockBulkEdit>
{
    public ApplyRestockBulkEditValidator()
    {
        RuleFor(command => command.Profiles).Must((command, profiles) => IsValid(command.WorkspaceId, profiles))
            .WithMessage("Choose a valid bulk edit of up to 25 changes.")
            .OverridePropertyName(ApplyRestockBulkEdit.SelectionMember);
    }

    static bool IsValid(WorkspaceId workspace, IEnumerable<RestockBulkProfile>? profiles)
    {
        RestockBulkProfile[] rows = [.. profiles ?? []];
        return rows.Length is > 0 and <= UndoChanges.MaximumChanges &&
            rows.All(row => row?.CharacterId is not null && row.CharacterId.Value != Guid.Empty &&
                row.Before is not null && row.Before.All(item => item is not null) &&
                new SaveRestockProfileValidator().Validate(new SaveRestockProfile(workspace, [row.CharacterId], row.After)).IsValid) &&
            rows.DistinctBy(row => row.CharacterId.Value).Count() == rows.Length;
    }
}

/// <summary>Reads each selected dependency when needed in the bulk edit's protected command unit.</summary>
/// <param name="pipeline">The command pipeline the reads run in.</param>
/// <param name="cancellationToken">The cancellation of the command.</param>
internal sealed class RestockBulkEditDependencies(ICommandPipeline pipeline, CancellationToken cancellationToken)
{
    internal Task<RestockProfile?> ProfileAt(RestockProfileId source) => Read<RestockProfile>(new ReadRestockBulkEditProfile(source));

    internal Task<CharacterDetail?> CharacterAt(CharacterId source) => Read<CharacterDetail>(new ReadRestockBulkEditCharacter(source));

    // The parent and each child resolve their own effective read-protection mode.
    internal static void RequireProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }
    }

    async Task<T?> Read<T>(object command) where T : class
    {
        RequireProtection();
        var read = await pipeline.Execute<RestockBulkEditSnapshot<T>>(command, cancellationToken);
        if (!read.IsSuccess)
            throw new RestockBulkEditDependencyReadFailed(read);

        var snapshot = read.Response ?? throw new RestockBulkEditDependencyReadFailed(
            CommandResult.Error(read.CorrelationId, "The bulk edit dependency read did not return a snapshot."));
        return snapshot.Value;
    }
}

// A successful protected read can find no row; a missing envelope is a pipeline failure.
internal sealed record RestockBulkEditSnapshot<T>(T? Value) where T : class;

[Command, ProtocolOnly]
internal sealed record ReadRestockBulkEditProfile(RestockProfileId ProfileSource)
{
    public RestockBulkEditSnapshot<RestockProfile> Handle([LookUpBy(nameof(ProfileSource))] RestockProfile? profile)
    {
        RestockBulkEditDependencies.RequireProtection();
        return new(profile);
    }
}

[Command, ProtocolOnly]
internal sealed record ReadRestockBulkEditCharacter(CharacterId CharacterSource)
{
    public RestockBulkEditSnapshot<CharacterDetail> Handle([LookUpBy(nameof(CharacterSource))] CharacterDetail? character)
    {
        RestockBulkEditDependencies.RequireProtection();
        return new(character);
    }
}

internal sealed class RestockBulkEditDependencyReadFailed(CommandResult result) : Exception("The bulk edit dependency read failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class RestockBulkEditDependencyReadFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as RestockBulkEditDependencyReadFailed)?.Result;
        return result is not null;
    }
}
