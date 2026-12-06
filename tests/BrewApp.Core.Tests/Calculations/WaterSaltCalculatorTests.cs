using BrewApp.Core.Calculations;
using BrewApp.Core.Profiles;
using BrewApp.Core.Recipes;

namespace BrewApp.Core.Tests.Calculations;

public sealed class WaterSaltCalculatorTests
{
    [Fact]
    public void Calculate_uses_source_water_target_and_salt_composition()
    {
        var source = new WaterProfile(
            "Source",
            [
                new WaterIonLevel("Chloride", 6.8m),
                new WaterIonLevel("Sulfate", 9.4m)
            ]);
        var target = new WaterProfile(
            "Target",
            [
                new WaterIonLevel("Chloride", 60m),
                new WaterIonLevel("Sulfate", 50m)
            ]);
        SaltSelection[] selections =
        [
            new("Chloride", "Calcium chloride"),
            new("Sulfate", "Calcium sulfate")
        ];
        var plan = new WaterSaltCalculator().Calculate(source, target, selections, 20m);

        Assert.Equal(2, plan.Additions.Count);
        Assert.Equal((60m - 6.8m) * 20m / 1000m / 0.492m, plan.Additions[0].AmountG);
        Assert.Equal((50m - 9.4m) * 20m / 1000m / 0.662m, plan.Additions[1].AmountG);
    }

    [Fact]
    public void Calculate_does_not_add_salt_when_source_level_meets_target()
    {
        var source = new WaterProfile("Source", [new WaterIonLevel("Chloride", 70m)]);
        var target = new WaterProfile("Target", [new WaterIonLevel("Chloride", 60m)]);
        SaltSelection[] selections = [new("Chloride", "Calcium chloride")];
        var plan = new WaterSaltCalculator().Calculate(source, target, selections, 20m);

        Assert.Equal(0m, plan.Additions[0].AmountG);
    }

    [Fact]
    public void Calculate_requires_a_source_value_for_every_target_ion()
    {
        var source = new WaterProfile("Source", []);
        var target = new WaterProfile("Target", [new WaterIonLevel("Chloride", 60m)]);
        SaltSelection[] selections = [new("Chloride", "Calcium chloride")];
        Assert.Throws<ArgumentException>(() =>
            new WaterSaltCalculator().Calculate(source, target, selections, 20m));
    }

    [Fact]
    public void Calculate_rejects_salts_outside_the_two_supported_options()
    {
        var source = new WaterProfile("Source", [new WaterIonLevel("Sodium", 0m)]);
        var target = new WaterProfile("Target", [new WaterIonLevel("Sodium", 10m)]);
        SaltSelection[] selections = [new("Sodium", "Sodium chloride")];

        Assert.Throws<ArgumentException>(() =>
            new WaterSaltCalculator().Calculate(source, target, selections, 20m));
    }

    [Fact]
    public void Calculate_uses_calcium_fraction_from_supported_salt_composition()
    {
        var source = new WaterProfile("Source", [new WaterIonLevel("Calcium", 17m)]);
        var target = new WaterProfile("Target", [new WaterIonLevel("Calcium", 40m)]);
        SaltSelection[] selections = [new("Calcium", "Calcium chloride")];

        var plan = new WaterSaltCalculator().Calculate(source, target, selections, 20m);

        Assert.Equal((40m - 17m) * 20m / 1000m / 0.278m, plan.Additions[0].AmountG);
    }
}
