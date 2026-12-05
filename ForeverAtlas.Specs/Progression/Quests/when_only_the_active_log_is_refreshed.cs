using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Quests.Journal;

namespace ForeverAtlas.Specs.Progression.Quests;

public class when_only_the_active_log_is_refreshed : Specification
{
    [Fact]
    public void should_keep_the_client_history_and_its_original_time()
    {
        var context = EventContext.EmptyWithEventSourceId(CharacterId.New());
        var at = DateTimeOffset.UnixEpoch.AddYears(50);
        var batch = ImportBatchId.New();
        var initial = QuestJournal.Reduce(new QuestStateObserved(batch, SectionCompleteness.Partial, at, [9910001], [9910002],
            "forever-atlas-addon", [new(9910002, "Synthetic quest")], at, at), null, context);
        var later = at.AddHours(1);
        var refreshed = QuestJournal.Reduce(new QuestStateObserved(batch, SectionCompleteness.Partial, later, [], [],
            "forever-atlas-addon", [], later), initial, context);

        refreshed.ObservedActive.Any().ShouldBeFalse();
        refreshed.ActiveObservedAt.ShouldEqual(later);
        refreshed.ObservedCompleted.Single().ShouldEqual(9910001);
        refreshed.CompletedObservedAt.ShouldEqual(at);
        refreshed.CompletedSource.ShouldEqual("forever-atlas-addon");
    }
}
