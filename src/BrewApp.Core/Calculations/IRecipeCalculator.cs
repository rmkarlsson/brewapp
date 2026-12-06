using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public interface IRecipeCalculator
{
    BrewPlan Calculate(RecipeDraft recipe, RecipeCalculationContext context);
}
