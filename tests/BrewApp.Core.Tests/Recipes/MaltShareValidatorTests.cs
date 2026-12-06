using BrewApp.Core.Recipes;

namespace BrewApp.Core.Tests.Recipes;

public sealed class MaltShareValidatorTests
{
    [Fact]
    public void Validate_accepts_shares_that_sum_to_100_percent()
    {
        var shares = new[]
        {
            new MaltShare("Pale malt", 60m),
            new MaltShare("Munich malt", 40m)
        };

        MaltShareValidator.Validate(shares);
    }

    [Theory]
    [InlineData(99.5)]
    [InlineData(100.5)]
    public void Validate_rejects_shares_that_do_not_sum_to_100_percent(decimal total)
    {
        var shares = new[]
        {
            new MaltShare("Pale malt", total),
            new MaltShare("Munich malt", 0.1m)
        };

        Assert.Throws<ArgumentException>(() => MaltShareValidator.Validate(shares));
    }
}
