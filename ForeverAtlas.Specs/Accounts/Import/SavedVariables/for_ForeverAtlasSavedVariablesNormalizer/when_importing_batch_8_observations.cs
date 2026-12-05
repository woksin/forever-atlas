using System.Text.Json;
using Cratis.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workshop.Enchanting.Yields;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_importing_batch_8_observations : Specification
{
    AccountExport _export = null!;
    ExportedSections _portable = null!;

    void Establish() => _export = ForeverAtlasSavedVariablesNormalizer.Normalize(LuaDataParser.Parse("""
        ForeverAtlasDB = {
            schema = 1, addonVersion = "0.2", accountToken = "fixture-account", deviceId = "fixture-device",
            exportGeneration = 1, gameBuild = "Classic", exportedAt = 1764849300,
            characters = { example = { name = "Example", observedAt = 1764849300, sections = {
                instanceRecaps = { version = 1, completeness = "partial", observedAt = 1764849300, rows = {
                    { id = "run:1", enteredAt = 1764849200 },
                } },
                rareSightings = { version = 1, completeness = "partial", observedAt = 1764849300, rows = {
                    { name = "Fixture NPC", classification = "rareelite", zone = "Fixture Zone", at = 1764849300 },
                } },
                hunterPets = { version = 1, completeness = "partial", observedAt = 1764849300,
                    stable = { at = 1764849300, pets = {} },
                },
                disenchantYields = { version = 1, completeness = "partial", observedAt = 1764849300, rows = {
                    { id = "fixture:1", itemId = 303, at = 1764849300, materials = { { itemId = 505, quantity = 2 } } },
                } },
            } } },
        }
        """, LuaParseLimits.Default).Values!).AccountExport!;

    void Because()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new ConceptAsJsonConverterFactory());
        var json = JsonSerializer.Serialize(_export, options);
        _portable = JsonSerializer.Deserialize<AccountExport>(json, options)!.Characters.Single().Sections;
    }

    [Fact] public void should_not_invent_an_exit_for_an_entry_only_run() => _portable.InstanceRecaps!.Rows.Single().ExitedAt.ShouldBeNull();
    [Fact] public void should_not_invent_gold_for_an_entry_only_run() => _portable.InstanceRecaps!.Rows.Single().GoldCopper.ShouldBeNull();
    [Fact] public void should_preserve_the_sighting_classification() => _portable.RareSightings!.Rows.Single().Classification.ShouldEqual("rareelite");
    [Fact] public void should_keep_an_empty_stable_distinct_from_no_observation() => _portable.HunterPets!.Stable!.Pets.Length.ShouldEqual(0);
    [Fact] public void should_keep_an_unobserved_active_pet_unknown() => _portable.HunterPets!.Active.ShouldBeNull();
    [Fact] public void should_preserve_the_disenchanted_item() => _portable.DisenchantYields!.Rows.Single().ItemId.ShouldEqual(303);
    [Fact] public void should_preserve_the_confirmed_material() => _portable.DisenchantYields!.Rows.Single().Materials.Single().ShouldEqual(new DisenchantMaterial(505, 2));
}
