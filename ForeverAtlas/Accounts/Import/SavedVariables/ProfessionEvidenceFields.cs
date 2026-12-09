using ForeverAtlas.Professions.Matrix.SkillLines;
using ForeverAtlas.Workshop.Crafting.VendorSightings;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

internal static class ProfessionEvidenceFields
{
    internal static ExportedProfessionSkillLines SkillLines(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        var snapshot = new ExportedProfessionSkillLines(fields.Int32("version"), completeness, at ?? default,
            fields.Array("lines", Line, ExportedProfessionSkillLines.MaximumLines) ?? throw fields.Invalid("lines", "must be a table"));
        return snapshot.IsValid() ? snapshot : throw fields.Invalid("lines", "must contain bounded, dated profession skill lines");
    }

    internal static ExportedRecipeVendorSightings VendorSightings(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        var snapshot = new ExportedRecipeVendorSightings(fields.Int32("version"), completeness, at ?? default,
            fields.Array("vendors", Vendor, ExportedRecipeVendorSightings.MaximumVendors) ?? [])
        {
            Merchants = fields.Array("merchants", Vendor, ExportedRecipeVendorSightings.MaximumVendors)
        };
        return snapshot.IsValid() ? snapshot : throw fields.Invalid("vendors", "must contain bounded, dated partial recipe vendor sightings");
    }

    static ProfessionSkillLine Line(SavedVariablesFields fields) =>
        new(fields.Text("name"), fields.Text("header"), fields.Int32("skill"), fields.Int32("maxSkill"));

    static RecipeVendorSnapshot Vendor(SavedVariablesFields fields) => new(fields.Text("vendor"), fields.Text("zone"), fields.Timestamp("at"),
        fields.Array("items", Item, ExportedRecipeVendorSightings.MaximumItems) ?? throw fields.Invalid("items", "must be a table"))
    {
        Position = fields.OptionalObject("position") is { } position ? Position(position) : null
    };

    static MerchantPosition Position(SavedVariablesFields fields)
    {
        var result = new MerchantPosition(fields.PositiveInt32("mapId"), fields.OptionalNumber("x") ?? double.NaN, fields.OptionalNumber("y") ?? double.NaN);
        fields.WarnAboutUnknownFields();
        return result;
    }

    static RecipeVendorItem Item(SavedVariablesFields fields) => new(fields.PositiveInt32("itemId"), fields.OptionalText("name"),
        fields.Integer("priceCopper"), fields.OptionalInt32("stock"), fields.OptionalBoolean("hasExtendedCost") == true)
    {
        BundleQuantity = fields.OptionalInt32("bundleQuantity")
    };
}
