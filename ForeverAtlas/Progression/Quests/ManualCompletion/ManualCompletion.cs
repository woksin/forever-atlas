using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Quests.ManualCompletion;

/// <summary>
/// The user's own statement that a quest is done. It never replaces an observation; both are kept with their provenance.
/// </summary>
[Command]
public record MarkQuestCompleteManually(CharacterId CharacterId, QuestKey Quest)
{
    public QuestMarkedCompleteManually Handle(TimeProvider clock) => new(Quest, clock.GetUtcNow());
}

public class MarkQuestCompleteManuallyValidator : CommandValidator<MarkQuestCompleteManually>
{
    public MarkQuestCompleteManuallyValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor<QuestKey>(command => command.Quest).NotNull().Must(quest => quest is null || quest.Value > 0).WithMessage("A quest id is a positive number.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("quest-marked-complete-manually")]
public record QuestMarkedCompleteManually(QuestKey Quest, DateTimeOffset MarkedAt);
