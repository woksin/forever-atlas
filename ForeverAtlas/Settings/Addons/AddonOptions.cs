namespace ForeverAtlas.Settings.Addons;

/// <summary>
/// Configuration for the addon compatibility center. The target Interface number is the only place the game build
/// the addons are judged against is defined.
/// </summary>
public sealed class AddonOptions
{
    public const string Section = "Addons";

    /// <summary>
    /// The TOC Interface number WoW Forever addons are expected to declare. Authors in the addon landscape research
    /// use 16001 (game version 1.60.1).
    /// </summary>
    public int TargetInterface { get; set; } = 16001;
}
