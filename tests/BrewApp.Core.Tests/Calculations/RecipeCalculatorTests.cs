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

    [Fact]
    public void Calculate_recalculates_malt_amount_when_target_og_changes_without_changing_shares()
    {
        var calculator = new RecipeCalculator(
            new RecipeVolumeCalculator(),
            new MaltBillCalculator());
        var originalRecipe = CreateRecipe(targetOgPlato: 10m);
        var changedRecipe = originalRecipe with { TargetOgPlato = 20m };

        var originalPlan = calculator.Calculate(originalRecipe, System, 0.72m, MaltCatalog);
        var changedPlan = calculator.Calculate(changedRecipe, System, 0.72m, MaltCatalog);

        Assert.True(changedPlan.MashMaltBill.TotalAmountKg > originalPlan.MashMaltBill.TotalAmountKg);
        Assert.Equal(originalRecipe.MashFermentables, changedRecipe.MashFermentables);
        Assert.Equal(60m, changedPlan.MashMaltBill.Items[0].Percentage);
        Assert.Equal(40m, changedPlan.MashMaltBill.Items[1].Percentage);
        Assert.Equal(changedPlan.MashMaltBill.TotalAmountKg * 0.6m, changedPlan.MashMaltBill.Items[0].AmountKg);
        Assert.Equal(changedPlan.MashMaltBill.TotalAmountKg * 0.4m, changedPlan.MashMaltBill.Items[1].AmountKg);
    }

    [Fact]
    public void Calculate_rejects_malt_missing_from_catalog()
    {
        var calculator = new RecipeCalculator(
            new RecipeVolumeCalculator(),
            new MaltBillCalculator());

        Assert.Throws<ArgumentException>(() =>
            calculator.Calculate(
                CreateRecipe(targetOgPlato: 10m),
                System,
                0.72m,
                [new MaltCatalogEntry("Other malt", 0.8m)]));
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
            ]);
}
