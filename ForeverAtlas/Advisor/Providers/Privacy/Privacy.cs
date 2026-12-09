using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Advisor.Providers.Privacy;

[Command]
[ProtocolOnly]
public record SetAiPrivacySettings(WorkspaceId WorkspaceId, AdvisorDataClasses DataClasses, Guid Revision)
{
    public AiPrivacySettingsChanged Handle() => new(DataClasses, Revision);
}

[OwnedBy(EventOwnership.Global)]
[EventType("ai-privacy-settings-changed")]
public record AiPrivacySettingsChanged(AdvisorDataClasses DataClasses, Guid Revision);

[Flags]
public enum AdvisorDataClasses
{
    None = 0,
    Characters = 1,
    Inventory = 2,
    Today = 4,
    ImportHistory = 8,
    NamesAndText = 16,
    TodayPlan = 32,
    All = Characters | Inventory | Today | ImportHistory | NamesAndText | TodayPlan
}
