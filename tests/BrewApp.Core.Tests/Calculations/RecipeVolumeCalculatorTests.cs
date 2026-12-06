using BrewApp.Core.Calculations;
using BrewApp.Core.Profiles;
using BrewApp.Core.Recipes;

namespace BrewApp.Core.Tests.Calculations;

public sealed class RecipeVolumeCalculatorTests
{
    [Fact]
    public void Calculate_works_back_from_fermenter_volume()
    {
        var recipe = new RecipeDraft(
            "Test recipe",
            9.2m,
            120m,
            20.5m,
            35m,
            [new MaltShare("Pale malt", 100m)],
            [new BoilHopShare("Magnum", 100m, 60m)],
            [],
            []);
        var system = new SystemProfile("Test system", 3m, 1.2m);

        var plan = new RecipeVolumeCalculator().Calculate(recipe, system);

        Assert.Equal(9.2m, plan.VolumeIntoFermenterL);
        Assert.Equal(10.4m, plan.PostBoilVolumeL);
        Assert.Equal(6m, plan.BoilOffL);
        Assert.Equal(16.4m, plan.PreBoilVolumeL);
        Assert.Equal(13m, plan.PreBoilOgPlato);
    }

    [Fact]
    public void Calculate_rejects_non_positive_fermenter_volume()
    {
        var recipe = new RecipeDraft(
            "Test recipe",
            0m,
            60m,
            12m,
            20m,
            [new MaltShare("Pale malt", 100m)],
            [new BoilHopShare("Magnum", 100m, 60m)],
            [],
            []);
        var system = new SystemProfile("Test system", 2m, 1m);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RecipeVolumeCalculator().Calculate(recipe, system));
    }
}
