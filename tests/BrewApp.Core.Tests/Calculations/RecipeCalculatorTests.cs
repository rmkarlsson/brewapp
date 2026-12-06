using BrewApp.Core.Calculations;
using BrewApp.Core.Profiles;
using BrewApp.Core.Recipes;

namespace BrewApp.Core.Tests.Calculations;

public sealed class RecipeCalculatorTests
{
    private static readonly SystemProfile System = new("Test system", 3m, 1.2m);
    private static readonly MaltCatalogEntry[] MaltCatalog =
    [
        new("Pale malt", 0.8m),
        new("Munich malt", 0.7m)
    ];
    private static readonly HopCatalogEntry[] HopCatalog =
    [
        new("Magnum", 0.17m),
        new("Styrian golding", 0.032m),
        new("Idaho 7", 0.12m),
        new("Simco", 0.132m)
    ];
    private static readonly WaterProfile SourceWater = new(
        "Source",
        [
            new WaterIonLevel("Chloride", 6.8m),
            new WaterIonLevel("Sulfate", 9.4m)
        ]);
    private static readonly WaterProfile TargetWater = new(
        "Target",
        [
            new WaterIonLevel("Chloride", 60m),
            new WaterIonLevel("Sulfate", 50m)
        ]);
    private static readonly SaltProfile[] SaltCatalog =
    [
        new("Calcium chloride", new Dictionary<string, decimal> { ["Chloride"] = 0.492m }),
        new("Calcium sulfate", new Dictionary<string, decimal> { ["Sulfate"] = 0.662m })
    ];
    private static readonly RecipeCalculationContext Context = new(
        System,
        0.72m,
        MaltCatalog,
        HopCatalog,
        SourceWater,
        TargetWater,
        SaltCatalog);

    [Fact]
    public void Calculate_recalculates_malt_amount_when_target_og_changes_without_changing_shares()
    {
        var calculator = new RecipeCalculator(
            new RecipeVolumeCalculator(),
            new MaltBillCalculator(),
            new BitteringHopCalculator(),
            new DryHopCalculator(),
            new WaterVolumeCalculator(),
            new WaterSaltCalculator());
        var originalRecipe = CreateRecipe(targetOgPlato: 10m);
        var changedRecipe = originalRecipe with { TargetOgPlato = 20m };

        var originalPlan = calculator.Calculate(originalRecipe, Context);
        var changedPlan = calculator.Calculate(changedRecipe, Context);

        Assert.True(changedPlan.MashMaltBill.TotalAmountKg > originalPlan.MashMaltBill.TotalAmountKg);
        Assert.True(changedPlan.BoilHops[0].AmountG > originalPlan.BoilHops[0].AmountG);
        Assert.Equal(originalRecipe.MashFermentables, changedRecipe.MashFermentables);
        Assert.Equal(60m, changedPlan.MashMaltBill.Items[0].Percentage);
        Assert.Equal(40m, changedPlan.MashMaltBill.Items[1].Percentage);
        Assert.Equal(changedPlan.MashMaltBill.TotalAmountKg * 0.6m, changedPlan.MashMaltBill.Items[0].AmountKg);
        Assert.Equal(changedPlan.MashMaltBill.TotalAmountKg * 0.4m, changedPlan.MashMaltBill.Items[1].AmountKg);
        Assert.Equal(85m, changedPlan.BoilHops[0].IbuPercentage);
        Assert.Equal(15m, changedPlan.BoilHops[1].IbuPercentage);
        Assert.Equal(36.8m, changedPlan.DryHops[0].AmountG);
        Assert.Equal(23m, changedPlan.DryHops[1].AmountG);
        Assert.Equal(
            changedPlan.Volumes.PreBoilVolumeL + changedPlan.MashMaltBill.GrainAbsorptionLossL,
            changedPlan.Water.TotalWaterL);
        Assert.Equal(
            (60m - 6.8m) * changedPlan.Water.TotalWaterL / 1000m / 0.492m,
            changedPlan.SaltAdditions.Additions[0].AmountG);
    }

    [Fact]
    public void Calculate_rejects_malt_missing_from_catalog()
    {
        var calculator = new RecipeCalculator(
            new RecipeVolumeCalculator(),
            new MaltBillCalculator(),
            new BitteringHopCalculator(),
            new DryHopCalculator(),
            new WaterVolumeCalculator(),
            new WaterSaltCalculator());

        Assert.Throws<ArgumentException>(() =>
            calculator.Calculate(
                CreateRecipe(targetOgPlato: 10m),
                Context with { MaltCatalog = [new MaltCatalogEntry("Other malt", 0.8m)] }));
    }

    private static RecipeDraft CreateRecipe(decimal targetOgPlato) =>
        new(
            "Test recipe",
            9.2m,
            120m,
            targetOgPlato,
            35m,
            [
                new MaltShare("Pale malt", 60m),
                new MaltShare("Munich malt", 40m)
            ],
            [
                new BoilHopShare("Magnum", 85m, 60m),
                new BoilHopShare("Styrian golding", 15m, 15m)
            ],
            [
                new DryHopAddition("Idaho 7", 4m, 3m),
                new DryHopAddition("Simco", 2.5m, 3m)
            ],
            [
                new SaltSelection("Chloride", "Calcium chloride"),
                new SaltSelection("Sulfate", "Calcium sulfate")
            ]);
}
