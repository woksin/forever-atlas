using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.RaidPrep.Assigning;

[Command]
public record AssignRaidPrep(
    WorkspaceId WorkspaceId,
    RaidPrepAssignmentId AssignmentId,
    RaidPrepTemplateId TemplateId,
    CharacterId CharacterId,
    RaidPlanId? RaidPlanId,
    RaidPrepRole? Role) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<RaidPrepAssigned, ValidationResult>> Handle(
        RaidPrepBook? book,
        [LookUpBy(nameof(CharacterId))] CharacterDirectoryEntry? character,
        ICommandPipeline pipeline,
        CancellationToken cancellationToken)
    {
        var template = book?.Templates.FirstOrDefault(candidate => candidate.Id == TemplateId);
        if (book is not { IsDeleted: false } || template is null)
        {
            return ValidationResult.Error("Choose a checklist template in this workspace.", [nameof(TemplateId)]);
        }
        if (character is not { RetiredAt: null } || character.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(CharacterId)]);
        }
        if (RaidPlanId is { } planId)
        {
            var check = await pipeline.Execute(new CheckRaidPrepPlanLink(WorkspaceId, planId, CharacterId), cancellationToken);
            if (!check.IsSuccess)
                throw new RaidPrepPlanLinkCheckFailed(check);
            if (check.ResponsePayload is not bool allowed)
                throw new InvalidOperationException("The raid prep plan link check did not return a decision.");
            if (!allowed)
                return ValidationResult.Error("Choose a raid plan in this workspace that is not cancelled and includes this character, or leave the link empty.", [nameof(RaidPlanId)]);
        }
        if (book.Assignments.Any(assignment => assignment.Id == AssignmentId ||
            (assignment.TemplateId == TemplateId && assignment.CharacterId == CharacterId && assignment.RaidPlanId == RaidPlanId)))
        {
            return ValidationResult.Error("This checklist is already assigned to that character for the selected raid plan (or with no plan).", [nameof(TemplateId)]);
        }

        var role = Role?.Value;
        role = string.IsNullOrWhiteSpace(role) ? null : role.Trim();
        var items = template.Items.Where(item => item.AppliesTo(CharacterId, role)).GroupBy(item => item.ItemId)
            .Select(group => new RaidPrepRequirement(group.Key, group.First().ItemName, group.Sum(item => (long)item.RequiredQuantity))).ToArray();
        if (items.Length == 0 && template.ManualItems.Length == 0)
        {
            return ValidationResult.Error("No checklist rows apply to this character and role.", [nameof(TemplateId)]);
        }

        return new RaidPrepAssigned(new(AssignmentId, TemplateId, template.Name, CharacterId, RaidPlanId, role, items, template.ManualItems, []));
    }
}

[Command, ProtocolOnly]
internal sealed record CheckRaidPrepPlanLink(WorkspaceId WorkspaceId, RaidPlanId RaidPlanId, CharacterId CharacterId)
{
    public bool Handle([LookUpBy(nameof(RaidPlanId))] RaidPlanLinkEligibility? plan) =>
        plan?.Allows(WorkspaceId, CharacterId) == true;
}

internal sealed class RaidPrepPlanLinkCheckFailed(CommandResult result) : Exception("The raid prep plan link check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class RaidPrepPlanLinkCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = context.Type == typeof(AssignRaidPrep) && exception is RaidPrepPlanLinkCheckFailed failure
            ? failure.Result
            : null;
        return result is not null;
    }
}

public class AssignRaidPrepValidator : CommandValidator<AssignRaidPrep>
{
    public AssignRaidPrepValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<RaidPrepAssignmentId>(command => command.AssignmentId).NotNull().Must(id => id is { Value: var value } && value != Guid.Empty);
        RuleFor<RaidPrepTemplateId>(command => command.TemplateId).NotNull().Must(id => id is { Value: var value } && value != Guid.Empty);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor<Raids.RaidPlanId?>(command => command.RaidPlanId).NotEqual(Raids.RaidPlanId.NotSet);
        RuleFor(command => command.Role == null ? null : command.Role.Value)
            .MaximumLength(60)
            .OverridePropertyName(nameof(AssignRaidPrep.Role));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("raid-prep-assigned")]
public record RaidPrepAssigned(RaidPrepAssignment Assignment);
