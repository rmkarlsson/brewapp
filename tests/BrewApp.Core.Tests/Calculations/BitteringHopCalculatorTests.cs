using BrewApp.Core.Calculations;

namespace BrewApp.Core.Tests.Calculations;

public sealed class BitteringHopCalculatorTests
{
    [Fact]
    public void Calculate_distributes_target_ibu_by_hop_percentages()
    {
        var calculator = new BitteringHopCalculator();
        HopAdditionInput[] hops =
        [
            new("Hop A", 80m, 60m, 0.1m),
            new("Hop B", 20m, 60m, 0.1m)
        ];

        var additions = calculator.Calculate(30m, 20m, 12m, 60m, hops);

        Assert.Equal(2, additions.Count);
        Assert.Equal(4m, additions[0].AmountG / additions[1].AmountG, precision: 8);
    }

    [Fact]
    public void Calculate_requires_ibu_shares_to_sum_to_100_percent()
    {
        var calculator = new BitteringHopCalculator();
        HopAdditionInput[] hops =
        [
            new("Hop A", 80m, 60m, 0.1m),
            new("Hop B", 10m, 30m, 0.1m)
        ];

        Assert.Throws<ArgumentException>(
            () => calculator.Calculate(30m, 20m, 12m, 60m, hops));
    }

    [Fact]
    public void Calculate_returns_no_additions_for_zero_ibu_and_no_hops()
    {
        var additions = new BitteringHopCalculator().Calculate(0m, 20m, 12m, 60m, []);

        Assert.Empty(additions);
    }
}
