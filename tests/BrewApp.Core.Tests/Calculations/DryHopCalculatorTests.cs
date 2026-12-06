using BrewApp.Core.Calculations;
using BrewApp.Core.Recipes;

namespace BrewApp.Core.Tests.Calculations;

public sealed class DryHopCalculatorTests
{
    [Fact]
    public void Calculate_uses_volume_into_fermenter_and_g_per_l()
    {
        DryHopAddition[] additions =
        [
            new("Hop A", 4m, 3m),
            new("Hop B", 2.5m, 3m)
        ];

        var plan = new DryHopCalculator().Calculate(9.2m, additions);

        Assert.Equal(36.8m, plan[0].AmountG);
        Assert.Equal(23m, plan[1].AmountG);
        Assert.Equal(3m, plan[0].ContactTimeDays);
    }

    [Fact]
    public void Calculate_rejects_non_positive_dosage_or_contact_time()
    {
        var calculator = new DryHopCalculator();

        Assert.Throws<ArgumentException>(() =>
            calculator.Calculate(9.2m, [new DryHopAddition("Hop A", 0m, 3m)]));
        Assert.Throws<ArgumentException>(() =>
            calculator.Calculate(9.2m, [new DryHopAddition("Hop A", 4m, 0m)]));
    }
}
