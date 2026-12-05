using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix.Records;

namespace ForeverAtlas.Professions.Recipes.MarkKnown;

/// <summary>
/// Marks a catalog recipe as known by a character on the user's word. It is not an observation.
/// </summary>
[Command]
public record MarkRecipeKnown(CharacterId CharacterId, int RecipeId)
{
    public Result<IEnumerable<RecipeMarkedKnown>, ValidationResult> Handle(CharacterProfessionRecords? records)
    {
        if (records is null)
        {
            return ValidationResult.Error("The character has not been observed in this workspace.", [nameof(CharacterId)]);
        }

        if (SyntheticCatalog.Recipe(RecipeId) is not { } recipe)
        {
            return ValidationResult.Error("The recipe is not in the catalog.", [nameof(RecipeId)]);
        }

        IEnumerable<RecipeMarkedKnown> marked = records.Recipes.Any(known => known.RecipeId == RecipeId)
            ? []
            : [new(recipe.ProfessionKey, RecipeId)];
        return Result<IEnumerable<RecipeMarkedKnown>, ValidationResult>.Success(marked);
    }
}

public class MarkRecipeKnownValidator : CommandValidator<MarkRecipeKnown>
{
    public MarkRecipeKnownValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.RecipeId).GreaterThan(0);
    }
}

[EventType("recipe-marked-known")]
public record RecipeMarkedKnown(string ProfessionKey, int RecipeId);
