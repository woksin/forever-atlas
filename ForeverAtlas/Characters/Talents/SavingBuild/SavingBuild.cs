using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Talents.Observing;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.Talents.SavingBuild;

[Command]
public record SaveTalentBuild(WorkspaceId WorkspaceId, CharacterId CharacterId, TalentBuildId BuildId,
    TalentBuildName? NewBuildName, PlannedTalent[] Talents) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public async Task<Result<IEnumerable<TalentBuildSaved>, ValidationResult>> Handle(CharacterDetail? character,
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, CharacterTalentPlans? plans, CharacterTalents? observed, IDecisionReads reads)
    {
        if (!TalentBuildCharacter.IsActive(WorkspaceId, CharacterId, character, workspace))
            return ValidationResult.Error(TalentBuildCharacter.NotAvailable, [nameof(CharacterId)]);
        var before = plans?.Find(BuildId);
        var name = NewBuildName is { } supplied ? new TalentBuildName(supplied.Value.Trim()) : before?.Name;
        if (name is null) return ValidationResult.Error(TalentBuildCharacter.BuildNotFound, [nameof(BuildId)]);

        var build = new TalentBuild(BuildId, name, [.. Talents.OrderBy(talent => talent.TreeIndex).ThenBy(talent => talent.Index)]);
        if (TalentBuild.Same(build, before)) return Result<IEnumerable<TalentBuildSaved>, ValidationResult>.Success([]);
        if (SaveRefusal(before, plans?.Builds.Length ?? 0) is { } refusal) return ValidationResult.Error(refusal, [nameof(BuildId)]);

        var latest = await LatestSnapshot(observed, workspace!, reads);
        if (!SupportsAllocation(build, before, latest))
            return ValidationResult.Error("Use the latest observed talents to plan new ranks. Import a fresh snapshot if needed.", [nameof(Talents)]);

        return Result<IEnumerable<TalentBuildSaved>, ValidationResult>.Success([new(WorkspaceId, build)]);
    }

    string? SaveRefusal(TalentBuild? before, int count)
    {
        if (NewBuildName is null) return null;
        if (before is not null) return "That talent build already exists. Open it to change its ranks.";
        return count < CharacterTalentPlans.MaximumBuilds ? null
            : $"This character has reached the limit of {CharacterTalentPlans.MaximumBuilds} talent builds. Delete one first.";
    }

    async Task<CharacterTalents?> LatestSnapshot(CharacterTalents? observed, WorkspaceContents workspace, IDecisionReads reads)
    {
        foreach (var route in (workspace.IdentityRoutes ?? []).Where(route => route.KeptCharacterId == CharacterId.Value).OrderBy(route => route.AliasCharacterId))
        {
            var alias = (await reads.Get<CharacterTalents>(route.AliasCharacterId)).Instance;
            if (Nullable.Compare(alias?.ObservedAt, observed?.ObservedAt) > 0) observed = alias;
        }
        return observed;
    }

    static bool SupportsAllocation(TalentBuild build, TalentBuild? prior, CharacterTalents? latest) =>
        (prior is not null || latest?.Tabs.Any(tab => tab.Talents.Length > 0) == true) &&
        build.Talents.All(talent => CanPlan(talent, prior, latest));

    static bool CanPlan(PlannedTalent talent, TalentBuild? prior, CharacterTalents? latest) =>
        (prior?.Talents.Contains(talent) ?? false) ||
        (latest?.Tabs.Any(tab => tab.Talents.Any(row => talent.Matches(tab, row))) ?? false);
}

public class SaveTalentBuildValidator : CommandValidator<SaveTalentBuild>
{
    public SaveTalentBuildValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.BuildId).NotNull().Must(id => id is { Value: var value } && value != Guid.Empty);
        RuleFor(command => command.NewBuildName).Must(name => name is null || TalentBuildName.IsValid(name));
        RuleFor(command => command.Talents).Must(PlannedTalent.ValidAllocation);
    }
}

[EventType("talent-build-saved")]
public record TalentBuildSaved(WorkspaceId WorkspaceId, TalentBuild Build);
