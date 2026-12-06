using BrewApp.Core.Calculations;

namespace BrewApp.Core.Tests.Calculations;

public sealed class WaterVolumeCalculatorTests
{
    [Fact]
    public void Calculate_adds_grain_absorption_to_pre_boil_volume()
    {
        var volumes = new RecipeVolumePlan(9.2m, 10.4m, 6m, 16.4m, 13m);
        var maltBill = new MaltBillPlan(4.5m, 3.6m, []);

        var plan = new WaterVolumeCalculator().Calculate(volumes, maltBill);

        Assert.Equal(20m, plan.TotalWaterL);
    }
}
