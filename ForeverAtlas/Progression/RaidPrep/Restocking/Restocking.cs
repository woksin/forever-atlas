using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Inventory.Restock.Templates;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.RaidPrep.Restocking;

/// <summary>Copies the player-chosen item requirements of an assigned checklist into the raider's restock profile.</summary>
[Command]
public record AddRaidPrepToRestock(WorkspaceId WorkspaceId, RaidPrepAssignmentId AssignmentId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        WorkspaceContents? workspace, RaidPrepBook? book, IDecisionReads reads)
    {
        if (workspace is not { IsDeleted: false } || FindAssignment(book) is not { } assignment)
        {
            return ValidationResult.Error("Choose an assigned checklist with item requirements in an active workspace.", [nameof(AssignmentId)]);
        }
        if (!await HasActiveCharacter(assignment, reads))
        {
            return ValidationResult.Error("The assigned character is no longer on this workspace roster.", [nameof(AssignmentId)]);
        }
        if (!await AllowsCharacter(assignment, reads))
        {
            return ValidationResult.Error("The linked raid plan no longer allows this character or has been cancelled.", [nameof(AssignmentId)]);
        }

        var id = RestockProfileId.For(WorkspaceId, assignment.CharacterId);
        var profile = (await reads.Get<RestockProfile>(id.Value)).Instance;
        var templates = (await reads.Get<RestockTemplateBook>(WorkspaceId.Value)).Instance?.Templates ?? [];
        // Copy unmet requirements only: a lower personal target must not replace a sufficient inherited target.
        var effective = templates.Length > 0 &&
            (await reads.Get<CharacterDetail>(assignment.CharacterId.Value)).Instance is { } character
            ? EffectiveRestock.ForCharacter(templates, character, profile)
            : profile;
        return CopyTargets(assignment, id, profile?.Items ?? [], effective?.Items ?? []);
    }

    RaidPrepAssignment? FindAssignment(RaidPrepBook? book) => book is { IsDeleted: false }
        ? book.Assignments.FirstOrDefault(candidate => candidate.Id == AssignmentId && candidate.Items.Length > 0)
        : null;

    async Task<bool> HasActiveCharacter(RaidPrepAssignment assignment, IDecisionReads reads)
    {
        var character = (await reads.Get<CharacterDirectoryEntry>(assignment.CharacterId.Value)).Instance;
        return character is { RetiredAt: null } && character.WorkspaceId == WorkspaceId;
    }

    async Task<bool> AllowsCharacter(RaidPrepAssignment assignment, IDecisionReads reads)
    {
        if (assignment.RaidPlanId is not { } raidId) return true;
        var plan = (await reads.Get<RaidPlan>(raidId.Value)).Instance;
        return plan is { Cancelled: false } && plan.WorkspaceId == WorkspaceId &&
            (!plan.Characters.Any() || plan.Characters.Contains(assignment.CharacterId));
    }

    Result<IEnumerable<EventForEventSourceId>, ValidationResult> CopyTargets(RaidPrepAssignment assignment, RestockProfileId id,
        RestockTarget[] existing, RestockTarget[] effective)
    {
        var merged = Merge(existing, effective, assignment.Items);
        if (merged is null || !FitsRestockProfile(assignment, merged))
        {
            return ValidationResult.Error("These requirements do not fit one Restock profile (up to 100 items and 1,000,000 units per item).", [nameof(AssignmentId)]);
        }

        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(existing.SequenceEqual(merged)
            ? []
            : [new(id, new RestockProfileSaved(WorkspaceId, assignment.CharacterId, merged))]);
    }

    bool FitsRestockProfile(RaidPrepAssignment assignment, RestockTarget[] targets) => new SaveRestockProfileValidator().Validate(new SaveRestockProfile(
        WorkspaceId, [assignment.CharacterId], [.. targets.Select(item => new RestockTargetInput(item.ItemId, item.ItemName, item.TargetQuantity, item.Note))])).IsValid;

    static RestockTarget[]? Merge(RestockTarget[] existing, RestockTarget[] effective, RaidPrepRequirement[] requirements)
    {
        if (requirements.Any(item => item.RequiredQuantity is <= 0 or > int.MaxValue)) return null;
        var quantities = effective.ToDictionary(target => target.ItemId, target => target.TargetQuantity);
        var merged = existing.ToDictionary(item => item.ItemId);
        foreach (var item in requirements)
        {
            var quantity = (int)item.RequiredQuantity;
            if (quantities.GetValueOrDefault(item.ItemId) >= quantity) continue;
            merged[item.ItemId] = merged.TryGetValue(item.ItemId, out var target)
                ? target with { TargetQuantity = Math.Max(target.TargetQuantity, quantity) }
                : new(item.ItemId, item.ItemName, quantity, null);
        }
        return [.. merged.Values];
    }
}

public class AddRaidPrepToRestockValidator : CommandValidator<AddRaidPrepToRestock>
{
    public AddRaidPrepToRestockValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.AssignmentId).NotNull().Must(id => id is { Value: var value } && value != Guid.Empty);
    }
}
