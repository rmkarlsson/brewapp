using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public sealed class RecipeCalculator(
    IRecipeVolumeCalculator volumeCalculator,
    IMaltBillCalculator maltBillCalculator,
    IBitteringHopCalculator bitteringHopCalculator,
    IDryHopCalculator dryHopCalculator,
    IWaterVolumeCalculator waterVolumeCalculator,
    IWaterSaltCalculator waterSaltCalculator) : IRecipeCalculator
{
    public BrewPlan Calculate(RecipeDraft recipe, RecipeCalculationContext context)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(context.System);
        ArgumentNullException.ThrowIfNull(context.MaltCatalog);
        ArgumentNullException.ThrowIfNull(context.HopCatalog);
        ArgumentNullException.ThrowIfNull(context.SourceWater);
        ArgumentNullException.ThrowIfNull(context.TargetWater);
        ArgumentNullException.ThrowIfNull(context.SaltCatalog);
        ArgumentNullException.ThrowIfNull(recipe.BoilHops);
        ArgumentNullException.ThrowIfNull(recipe.DryHops);
        ArgumentNullException.ThrowIfNull(recipe.SaltSelections);

        if (string.IsNullOrWhiteSpace(recipe.Name))
        {
            throw new ArgumentException("Recipe name is required.", nameof(recipe));
        }

        if (recipe.TargetIbu < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(recipe), "Target IBU cannot be negative.");
        }

        MaltShareValidator.Validate(recipe.MashFermentables);
        if (recipe.BoilHops.Count == 0 && recipe.TargetIbu > 0)
        {
            throw new ArgumentException("Bittering hops are required when target IBU is greater than zero.", nameof(recipe));
        }

        if (recipe.BoilHops.Count > 0)
        {
            IbuShareValidator.Validate(recipe.BoilHops);
        }

        var catalogByName = new Dictionary<string, MaltCatalogEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in context.MaltCatalog)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.Name))
            {
                throw new ArgumentException("Each malt catalog entry must have a name.", nameof(context));
            }

            if (entry.ExtractPotential <= 0 || entry.ExtractPotential > 1)
            {
                throw new ArgumentException(
                    $"Malt '{entry.Name}' must have an extract potential greater than 0 and at most 1.",
                    nameof(context));
            }

            if (!catalogByName.TryAdd(entry.Name, entry))
            {
                throw new ArgumentException($"Duplicate malt catalog entry '{entry.Name}'.", nameof(context));
            }
        }

        var maltInputs = recipe.MashFermentables
            .Select(share =>
            {
                if (!catalogByName.TryGetValue(share.Name, out var entry))
                {
                    throw new ArgumentException($"Malt '{share.Name}' was not found in the malt catalog.", nameof(context));
                }

                return new MaltBillInput(share.Name, share.Percentage, entry.ExtractPotential);
            })
            .ToArray();

        var hopCatalogByName = new Dictionary<string, HopCatalogEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in context.HopCatalog)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.Name))
            {
                throw new ArgumentException("Each hop catalog entry must have a name.", nameof(context));
            }

            if (entry.AlphaAcidFraction <= 0 || entry.AlphaAcidFraction > 1)
            {
                throw new ArgumentException(
                    $"Hop '{entry.Name}' must have an alpha acid fraction greater than 0 and at most 1.",
                    nameof(context));
            }

            if (!hopCatalogByName.TryAdd(entry.Name, entry))
            {
                throw new ArgumentException($"Duplicate hop catalog entry '{entry.Name}'.", nameof(context));
            }
        }

        var hopInputs = recipe.BoilHops
            .Select(share =>
            {
                if (!hopCatalogByName.TryGetValue(share.Name, out var entry))
                {
                    throw new ArgumentException($"Hop '{share.Name}' was not found in the hop catalog.", nameof(context));
                }

                return new HopAdditionInput(
                    share.Name,
                    share.IbuPercentage,
                    share.BoilTimeMin,
                    entry.AlphaAcidFraction);
            })
            .ToArray();

        foreach (var addition in recipe.DryHops)
        {
            if (addition is null || !hopCatalogByName.ContainsKey(addition.Name))
            {
                throw new ArgumentException(
                    $"Dry hop '{addition?.Name}' was not found in the hop catalog.",
                    nameof(context));
            }
        }

        var volumes = volumeCalculator.Calculate(recipe, context.System);
        var maltBill = maltBillCalculator.Calculate(
            volumes.PreBoilOgPlato,
            volumes.PreBoilVolumeL,
            context.MashEfficiency,
            maltInputs);
        var averageOgPlato = (volumes.PreBoilOgPlato + recipe.TargetOgPlato) / 2m;
        var boilHops = bitteringHopCalculator.Calculate(
            recipe.TargetIbu,
            volumes.PreBoilVolumeL,
            averageOgPlato,
            recipe.BoilTimeMin,
            hopInputs);
        var dryHops = dryHopCalculator.Calculate(volumes.VolumeIntoFermenterL, recipe.DryHops);
        var water = waterVolumeCalculator.Calculate(volumes, maltBill);
        var saltAdditions = waterSaltCalculator.Calculate(
            context.SourceWater,
            context.TargetWater,
            recipe.SaltSelections,
            context.SaltCatalog,
            water.TotalWaterL);

        return new BrewPlan(volumes, maltBill, boilHops, dryHops, water, saltAdditions);
    }
}
