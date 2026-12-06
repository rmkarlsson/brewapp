using BrewApp.Core.Profiles;
using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public sealed class RecipeCalculator(
    IRecipeVolumeCalculator volumeCalculator,
    IMaltBillCalculator maltBillCalculator) : IRecipeCalculator
{
    public BrewPlan Calculate(
        RecipeDraft recipe,
        SystemProfile system,
        decimal mashEfficiency,
        IReadOnlyCollection<MaltCatalogEntry> maltCatalog)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        ArgumentNullException.ThrowIfNull(system);
        ArgumentNullException.ThrowIfNull(maltCatalog);

        if (string.IsNullOrWhiteSpace(recipe.Name))
        {
            throw new ArgumentException("Recipe name is required.", nameof(recipe));
        }

        if (recipe.TargetIbu < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(recipe), "Target IBU cannot be negative.");
        }

        MaltShareValidator.Validate(recipe.MashFermentables);

        var catalogByName = new Dictionary<string, MaltCatalogEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in maltCatalog)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.Name))
            {
                throw new ArgumentException("Each malt catalog entry must have a name.", nameof(maltCatalog));
            }

            if (entry.ExtractPotential <= 0 || entry.ExtractPotential > 1)
            {
                throw new ArgumentException(
                    $"Malt '{entry.Name}' must have an extract potential greater than 0 and at most 1.",
                    nameof(maltCatalog));
            }

            if (!catalogByName.TryAdd(entry.Name, entry))
            {
                throw new ArgumentException($"Duplicate malt catalog entry '{entry.Name}'.", nameof(maltCatalog));
            }
        }

        var maltInputs = recipe.MashFermentables
            .Select(share =>
            {
                if (!catalogByName.TryGetValue(share.Name, out var entry))
                {
                    throw new ArgumentException($"Malt '{share.Name}' was not found in the malt catalog.", nameof(maltCatalog));
                }

                return new MaltBillInput(share.Name, share.Percentage, entry.ExtractPotential);
            })
            .ToArray();

        var volumes = volumeCalculator.Calculate(recipe, system);
        var maltBill = maltBillCalculator.Calculate(
            volumes.PreBoilOgPlato,
            volumes.PreBoilVolumeL,
            mashEfficiency,
            maltInputs);

        return new BrewPlan(volumes, maltBill);
    }
}
