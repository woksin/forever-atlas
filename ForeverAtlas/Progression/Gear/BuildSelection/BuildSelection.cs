using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;

namespace ForeverAtlas.Progression.Gear.BuildSelection;

/// <summary>
/// Selects the target build for a role on a character. A character keeps one build per role; the last one selected is active.
/// </summary>
[Command]
public record SelectTargetBuild(
    CharacterId CharacterId,
    GearRole Role,
    ContentKey? ContentGoal,
    string Stage,
    string WeightSetKey,
    int WeightSetVersion)
{
    public TargetBuildSelected Handle() =>
        new(Role, ContentGoal, Stage, WeightSetKey, WeightSetVersion, FixtureCatalog.Build, FixtureCatalog.Version.Version);
}

public class SelectTargetBuildValidator : CommandValidator<SelectTargetBuild>
{
    public SelectTargetBuildValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Role).IsInEnum();
        RuleFor(command => command.Stage).NotEmpty().MaximumLength(60);
        RuleFor<ContentKey?>(command => command.ContentGoal)
            .Must(content => content is null || string.IsNullOrEmpty(content.Value) || FixtureCatalog.ContentFor(content.Value) is not null)
            .WithMessage("The content goal is not in the active catalog.");
        RuleFor(command => command.WeightSetKey)
            .Must(key => !string.IsNullOrWhiteSpace(key) && (key.StartsWith(FixtureCatalog.FixtureWeightSetPrefix, StringComparison.Ordinal)
                ? FixtureCatalog.WeightSet(key) is not null
                : Guid.TryParse(key, out _)))
            .WithMessage("The weight set is neither a catalog weight set nor a saved custom weight set.");
        RuleFor(command => command.WeightSetVersion).GreaterThanOrEqualTo(1);
    }
}

[EventType("target-build-selected")]
public record TargetBuildSelected(
    GearRole Role,
    ContentKey? ContentGoal,
    string Stage,
    string WeightSetKey,
    int WeightSetVersion,
    GameBuild GameBuild,
    string CatalogVersion);
