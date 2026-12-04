namespace ForeverAtlas.Professions.Catalog;

/// <summary>
/// Recipe difficulty colour and the skill-up chance assumed for it (spec §12.2).
/// </summary>
public static class SkillColor
{
    public const string Unavailable = "unavailable";
    public const string Orange = "orange";
    public const string Yellow = "yellow";
    public const string Green = "green";
    public const string Grey = "grey";

    public const string ChanceModel =
        "Skill-up chance: 100% while orange, 0% when grey, and assumed to fall linearly from the yellow threshold to the grey threshold. " +
        "The linear part is an assumption that is not verified for this game build.";

    public static string Of(CatalogRecipe recipe, int skill) =>
        skill < recipe.RequiredSkill ? Unavailable :
        skill < recipe.YellowAt ? Orange :
        skill < recipe.GreenAt ? Yellow :
        skill < recipe.GreyAt ? Green : Grey;

    /// <summary>
    /// Chance of one skill point from one craft at the given skill.
    /// </summary>
    public static decimal Chance(CatalogRecipe recipe, int skill)
    {
        if (skill < recipe.RequiredSkill || skill >= recipe.GreyAt)
        {
            return 0m;
        }

        if (skill < recipe.YellowAt || recipe.GreyAt <= recipe.YellowAt)
        {
            return 1m;
        }

        return (recipe.GreyAt - skill) / (decimal)(recipe.GreyAt - recipe.YellowAt);
    }
}
