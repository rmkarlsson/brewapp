using BrewApp.Core.Profiles;
using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public sealed class RecipeVolumeCalculator : IRecipeVolumeCalculator
{
    public RecipeVolumePlan Calculate(RecipeDraft recipe, SystemProfile system)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        ArgumentNullException.ThrowIfNull(system);

        if (recipe.BatchSizeL <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(recipe), "Batch size must be greater than zero.");
        }

        if (recipe.BoilTimeMin < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(recipe), "Boil time cannot be negative.");
        }

        if (recipe.TargetOgPlato <= 0 || recipe.TargetOgPlato >= 100)
        {
            throw new ArgumentOutOfRangeException(nameof(recipe), "Target OG must be greater than 0 and less than 100 °P.");
        }

        if (system.BoilOffLitersPerHour < 0 || system.TrubLossLiters < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(system), "System volume losses cannot be negative.");
        }

        var postBoilVolumeL = recipe.BatchSizeL + system.TrubLossLiters;
        var boilOffL = recipe.BoilTimeMin / 60m * system.BoilOffLitersPerHour;
        var preBoilVolumeL = postBoilVolumeL + boilOffL;
        var preBoilOgPlato = recipe.TargetOgPlato * postBoilVolumeL / preBoilVolumeL;

        return new RecipeVolumePlan(
            recipe.BatchSizeL,
            postBoilVolumeL,
            boilOffL,
            preBoilVolumeL,
            preBoilOgPlato);
    }
}
