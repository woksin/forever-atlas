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
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.Roster.Roles.BulkEditing;

/// <summary>
/// Sets the same roles on several characters as one bulk edit: every selected character changes or none does, and one
/// "Undo all" takes the whole step back. A character that already has the roles leaves no fact.
/// </summary>
/// <param name="WorkspaceId">The workspace of the characters.</param>
/// <param name="CharacterIds">The selected characters.</param>
/// <param name="AssignedRoles">The roles every selected character gets.</param>
[Command]
public record ApplyCharacterRolesBulkEdit(WorkspaceId WorkspaceId, IEnumerable<CharacterId>? CharacterIds, IEnumerable<CharacterRole>? AssignedRoles)
    : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        WorkspaceContents? workspace, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false }) return Missing("Workspace");

        CharacterId[] ids = [.. CharacterIds ?? []];
        var reads = new CharacterRolesBulkEditDependencies(pipeline, cancellationToken);
        var roles = AssignedRoles!.Order().ToArray();
        List<EventForEventSourceId> events = [];
        foreach (var id in ids)
        {
            if (!workspace.CharacterIds.Contains(id.Value) || await reads.CharacterAt(id) is not { RetiredAt: null } character ||
                character.WorkspaceId != WorkspaceId)
            {
                return Missing("Character");
            }

            if (!roles.SequenceEqual(character.Roles ?? [])) events.Add(new(character.Id, new CharacterRolesSet(roles)));
        }

        return Record(events);
    }

    // The facts are on the characters' own streams; the marker on the workspace stream names them.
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

    static ValidationResult InvalidSelection() => ValidationResult.Error("Choose a valid bulk edit of up to 25 changes.", [nameof(CharacterIds)]);

    static ValidationResult Missing(string type) => ValidationResult.Error($"{type} not found in this workspace.", [nameof(WorkspaceId)]);
}

public class ApplyCharacterRolesBulkEditValidator : CommandValidator<ApplyCharacterRolesBulkEdit>
{
    public ApplyCharacterRolesBulkEditValidator()
    {
        RuleFor(command => command.CharacterIds)
            .Must((command, ids) => ValidIds(ids) && command.AssignedRoles is not null && CharacterRolesSet.IsValid(command.AssignedRoles.ToArray()))
            .WithMessage("Choose a valid bulk edit of up to 25 changes.");
    }

    static bool ValidIds(IEnumerable<CharacterId>? characterIds)
    {
        CharacterId[] ids = [.. characterIds ?? []];
        return ids.Length is > 0 and <= UndoChanges.MaximumChanges && ids.All(id => id is not null && id.Value != Guid.Empty) &&
            ids.DistinctBy(id => id.Value).Count() == ids.Length;
    }
}

/// <summary>The protected reads of the bulk edit: each selected character joins the command's append conditions.</summary>
/// <param name="pipeline">The command pipeline the reads run in.</param>
/// <param name="cancellationToken">The command's cancellation.</param>
internal sealed class CharacterRolesBulkEditDependencies(ICommandPipeline pipeline, CancellationToken cancellationToken)
{
    internal async Task<CharacterDetail?> CharacterAt(CharacterId source)
    {
        RequireProtection();
        var read = await pipeline.Execute<CharacterRolesBulkEditSnapshot>(new ReadCharacterRolesBulkEditCharacter(source), cancellationToken);
        if (!read.IsSuccess)
            throw new CharacterRolesBulkEditDependencyReadFailed(read);

        var snapshot = read.Response ?? throw new CharacterRolesBulkEditDependencyReadFailed(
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
internal sealed record CharacterRolesBulkEditSnapshot(CharacterDetail? Value);

[Command, ProtocolOnly]
internal sealed record ReadCharacterRolesBulkEditCharacter(CharacterId CharacterSource)
{
    public CharacterRolesBulkEditSnapshot Handle([LookUpBy(nameof(CharacterSource))] CharacterDetail? character)
    {
        CharacterRolesBulkEditDependencies.RequireProtection();
        return new(character);
    }
}

internal sealed class CharacterRolesBulkEditDependencyReadFailed(CommandResult result) : Exception("The bulk edit dependency read failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class CharacterRolesBulkEditDependencyReadFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as CharacterRolesBulkEditDependencyReadFailed)?.Result;
        return result is not null;
    }
}
