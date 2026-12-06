using BrewApp.Core.Profiles;
using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public interface IRecipeVolumeCalculator
{
    RecipeVolumePlan Calculate(RecipeDraft recipe, SystemProfile system);
}
