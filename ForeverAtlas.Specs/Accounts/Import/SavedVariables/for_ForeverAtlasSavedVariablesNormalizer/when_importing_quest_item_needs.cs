using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Progression.Quests.ItemNeeds;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_importing_quest_item_needs : Specification
{
    NormalizationResult _normalized = null!;

    void Because() => _normalized = ForeverAtlasSavedVariablesNormalizer.Normalize(LuaDataParser.Parse("""
        ForeverAtlasDB = {
            schema = 1, addonVersion = "0.2", accountToken = "Fixture account", deviceId = "fixture-device",
            exportGeneration = 1, gameBuild = "Classic", exportedAt = 1764849300,
            characters = {
                juniper = { name = "Juniper", observedAt = 1764849300, sections = {
                    questItemNeeds = { version = 1, completeness = "partial", observedAt = 1764849300, rows = {
                        { questId = 17, questTitle = "Supplies", objective = 1, text = "Gather cloth", itemId = 321, have = 0, need = 3, finished = false },
                        { questId = 17, questTitle = "Supplies", objective = 2, text = "Gather thread" },
                    } },
                } },
                aster = { name = "Aster", observedAt = 1764849300, sections = {
                    questItemNeeds = { version = 1, completeness = "partial", observedAt = 1764849300, rows = {} },
                } },
            },
        }
        """, LuaParseLimits.Default).Values!);

    [Fact] public void should_preserve_explicit_item_progress() => NeedsOf("Juniper").Rows.Single(row => row.Objective == 1)
        .ShouldEqual(new QuestItemObjective(17, "Supplies", 1, "Gather cloth", 321, 0, 3, false));

    [Fact] public void should_keep_unidentified_objectives_without_inventing_progress() => NeedsOf("Juniper").Rows.Single(row => row.Objective == 2)
        .ShouldEqual(new QuestItemObjective(17, "Supplies", 2, "Gather thread", null, null, null, null));

    [Fact] public void should_keep_an_observed_empty_log_distinct_from_a_missing_capture() => NeedsOf("Aster").Rows.Length.ShouldEqual(0);

    ExportedQuestItemNeeds NeedsOf(string name) => _normalized.AccountExport!.Characters.Single(character => character.Name.Value == name).Sections.QuestItemNeeds!;
}
