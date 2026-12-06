using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public sealed class BitteringHopCalculator : IBitteringHopCalculator
{
    public IReadOnlyList<HopAdditionPlan> Calculate(
        decimal targetIbu,
        decimal wortVolumeL,
        decimal wortOgPlato,
        decimal totalBoilTimeMin,
        IReadOnlyCollection<HopAdditionInput> hops)
    {
        ArgumentNullException.ThrowIfNull(hops);

        if (targetIbu < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetIbu));
        }

        if (wortVolumeL <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(wortVolumeL));
        }

        if (wortOgPlato <= 0 || wortOgPlato >= 100)
        {
            throw new ArgumentOutOfRangeException(nameof(wortOgPlato));
        }

        if (totalBoilTimeMin < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalBoilTimeMin));
        }

        if (hops.Count == 0)
        {
            if (targetIbu == 0)
            {
                return [];
            }

            throw new ArgumentException("Bittering hops are required when target IBU is greater than zero.", nameof(hops));
        }

        if (hops.Any(hop => hop is null || string.IsNullOrWhiteSpace(hop.Name)))
        {
            throw new ArgumentException("Each bittering hop input must have a name.", nameof(hops));
        }

        IbuShareValidator.Validate(hops
            .Select(hop => new BoilHopShare(hop.Name, hop.IbuPercentage, hop.BoilTimeMin))
            .ToArray());

        if (hops.Any(hop => hop.AlphaAcidFraction <= 0 || hop.AlphaAcidFraction > 1))
        {
            throw new ArgumentOutOfRangeException(nameof(hops), "Alpha acid fraction must be greater than zero and at most 1.");
        }

        if (hops.Any(hop => hop.BoilTimeMin > totalBoilTimeMin))
        {
            throw new ArgumentException("Hop addition boil time cannot exceed the recipe boil time.", nameof(hops));
        }

        return hops.Select(hop =>
        {
            var utilization = TinsethUtilization(wortOgPlato, hop.BoilTimeMin);
            if (utilization <= 0)
            {
                throw new ArgumentException(
                    $"Hop '{hop.Name}' must have a positive boil time to contribute the target IBU.",
                    nameof(hops));
            }

            var ibuContribution = (double)(targetIbu * hop.IbuPercentage / 100m);
            var amountG = ibuContribution * (double)wortVolumeL
                / (1000d * (double)hop.AlphaAcidFraction * utilization);

            return new HopAdditionPlan(
                hop.Name,
                hop.IbuPercentage,
                hop.BoilTimeMin,
                (decimal)amountG);
        }).ToArray();
    }

    private static double TinsethUtilization(decimal wortOgPlato, decimal boilTimeMin)
    {
        var plato = (double)wortOgPlato;
        var originalGravity = 1d + plato / (258.6d - (plato / 258.2d * 227.1d));
        var gravityFactor = 1.65d * Math.Pow(0.000125d, originalGravity - 1d);
        var timeFactor = (1d - Math.Exp(-0.04d * (double)boilTimeMin)) / 4.15d;
        return gravityFactor * timeFactor;
    }
}
