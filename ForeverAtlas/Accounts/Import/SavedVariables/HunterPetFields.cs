using ForeverAtlas.Characters.Pets.Roster;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class HunterPetFields
{
    internal static ExportedHunterPets? Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        if (completeness != SectionCompleteness.Partial || fields.OptionalInt32("version") != 1 || at is null) return null;
        var active = fields.OptionalObject("active");
        var stable = fields.OptionalObject("stable");
        var activeAt = active?.OptionalTimestamp("at");
        var stableAt = stable?.OptionalTimestamp("at");
        var activePet = active?.OptionalObject("pet");
        var pets = stable?.Array("pets", Pet, ExportedHunterPets.MaximumRows);
        active?.WarnAboutUnknownFields();
        stable?.WarnAboutUnknownFields();
        var normalized = new ExportedHunterPets(1, at.Value,
            activeAt is not null && activePet is not null ? new(activeAt.Value, Pet(activePet)) : null,
            stableAt is not null && pets is not null ? new(stableAt.Value, pets) : null);
        activePet?.WarnAboutUnknownFields();
        return normalized.IsValid() ? normalized : throw fields.Invalid("active", "invalid hunter pet observation");
    }

    static ObservedHunterPet Pet(SavedVariablesFields row) => new(row.Text("name"), row.OptionalText("family"), row.OptionalInt32("level"),
        row.OptionalText("loyalty"), row.OptionalInt32("happiness"));
}
