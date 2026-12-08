using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_QuestProgressFile;

public class when_reading_quest_evidence : Specification
{
    [Theory]
    [InlineData("Questie", "QuestieConfig = { char = { ['Synthetic - PvE'] = { complete = { [9910001] = true, [9910002] = true, [9910003] = false, [0] = true } } } }")]
    [InlineData("RestedXP", "RXPCTrackingData = { profileKeys = { ['Synthetic - PvE'] = 'Default' }, profiles = { Default = { trackedGuid = 'Synthetic', levels = { [20] = { quests = { Zone = { [9910001] = 25, [9910002] = 100, [9910003] = 0, [9910004] = -1 } } }, [21] = { quests = { Zone = { [9910001] = 25 } } } } } } }")]
    public void should_keep_only_supported_distinct_positive_evidence(string source, string content)
    {
        QuestProgressFile.Parse(content).TryGetResult(out var file).ShouldBeTrue();
        file!.Source.ShouldEqual(source);
        var character = file.Characters.Single();
        character.Key.ShouldEqual("Synthetic - PvE");
        character.CompletedQuestIds.SequenceEqual([9910001, 9910002]).ShouldBeTrue();
    }

    [Theory]
    [InlineData("QuestieConfigCharacter = {}")]
    [InlineData("QuestieConfig = { char = { Synthetic = { complete = { [9910001] = true, [9910004] = 1 } } } }")]
    [InlineData("QuestieConfig = { char = { Synthetic = { complete = { [9910001] = true, ['9910005'] = true } } } }")]
    [InlineData("RXPCTrackingData = { profileKeys = { Synthetic = 'Default' }, profiles = { Default = { trackedGuid = 'Synthetic', levels = { [20] = { quests = { Zone = { [9910001] = 25, [9910004] = true } } } } } } }")]
    [InlineData("QuestieConfig = { char = { Synthetic = { complete = { [9910001] = true, [9910001] = false } } } }")]
    [InlineData("GuidelimeDataChar = { progress = { Guide = { [1] = { completed = true } } } }")]
    [InlineData("RXPCData = { completedSteps = { [9910001] = true } }")]
    [InlineData("RXPCTrackingData = { profileKeys = { A = 'Default', B = 'Default' }, profiles = { Default = { trackedGuid = 'Synthetic', levels = { [20] = { quests = { Zone = { [9910001] = 25 } } } } } } }")]
    [InlineData("RXPCTrackingData = { profileKeys = { Synthetic = 'Default' }, profiles = { Default = { trackedGuid = 'Synthetic', levelsArchive = { OldGuid = {} }, levels = { [20] = { quests = { Zone = { [9910001] = 25 } } } } } } }")]
    [InlineData("QuestieConfig = buildData()")]
    public void should_reject_files_without_attributable_literal_quest_evidence(string content) =>
        QuestProgressFile.Parse(content).TryGetResult(out _).ShouldBeFalse();
}
