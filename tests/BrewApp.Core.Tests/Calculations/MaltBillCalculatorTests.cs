using BrewApp.Core.Calculations;

namespace BrewApp.Core.Tests.Calculations;

public sealed class MaltBillCalculatorTests
{
    [Fact]
    public void Calculate_distributes_total_malt_by_recipe_weight_percentages()
    {
        var calculator = new MaltBillCalculator();
        MaltBillInput[] malts =
        [
            new("Pale malt", 60m, 0.8m),
            new("Munich malt", 40m, 0.7m)
        ];

        var plan = calculator.Calculate(10m, 20m, 0.8m, malts);

        Assert.Equal(plan.TotalAmountKg * 0.6m, plan.Items[0].AmountKg);
        Assert.Equal(plan.TotalAmountKg * 0.4m, plan.Items[1].AmountKg);
        Assert.Equal(plan.TotalAmountKg, plan.Items.Sum(item => item.AmountKg));
    }

    [Fact]
    public void Calculate_iterates_until_grain_absorption_is_accounted_for()
    {
        var calculator = new MaltBillCalculator();
        MaltBillInput[] malts =
        [
            new("Pale malt", 60m, 0.8m),
            new("Munich malt", 40m, 0.7m)
        ];

        var plan = calculator.Calculate(10m, 20m, 0.8m, malts);
        var weightedExtractAtEfficiency = (0.6m * 0.8m + 0.4m * 0.7m) * 0.8m;
        var exactTotalMaltKg = (10m / 100m * 20m)
            / (weightedExtractAtEfficiency - 10m / 100m * 0.8m);

        Assert.InRange(Math.Abs(exactTotalMaltKg - plan.TotalAmountKg), 0m, 0.1m);
    }

    [Fact]
    public void Calculate_rejects_efficiency_outside_zero_to_one()
    {
        var calculator = new MaltBillCalculator();
        MaltBillInput[] malts = [new("Pale malt", 100m, 0.8m)];

        Assert.Throws<ArgumentOutOfRangeException>(
            () => calculator.Calculate(10m, 20m, 0m, malts));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => calculator.Calculate(10m, 20m, 1.1m, malts));
    }

    [Fact]
    public void Calculate_rejects_inputs_that_cannot_converge()
    {
        var calculator = new MaltBillCalculator();
        MaltBillInput[] malts = [new("Pale malt", 100m, 0.1m)];

        Assert.Throws<ArgumentException>(
            () => calculator.Calculate(90m, 20m, 0.1m, malts));
    }
}
