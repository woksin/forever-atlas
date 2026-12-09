using ForeverAtlas.Characters.WeaponSkills.Observing;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

internal static class WeaponSkillFields
{
    internal static ExportedWeaponSkillLines SkillLines(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        var snapshot = new ExportedWeaponSkillLines(fields.Int32("version"), completeness, at ?? default,
            fields.Array("lines", Line, ExportedWeaponSkillLines.MaximumLines) ?? []);
        return snapshot.IsValid() ? snapshot : throw fields.Invalid("lines", "must contain a dated partial skill line observation");
    }

    static ObservedSkillLine Line(SavedVariablesFields fields) =>
        new(fields.Text("name"), fields.Text("header"), fields.Int32("rank"), fields.OptionalInt32("maxRank"));
}
