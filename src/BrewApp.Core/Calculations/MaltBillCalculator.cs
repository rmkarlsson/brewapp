using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public sealed class MaltBillCalculator : IMaltBillCalculator
{
    public const decimal DefaultGrainAbsorptionLitersPerKg = 0.8m;

    private const decimal ConvergenceToleranceKg = 0.1m;
    private const int MaximumIterations = 100;

    private readonly decimal _grainAbsorptionLitersPerKg;

    public MaltBillCalculator(
        decimal grainAbsorptionLitersPerKg = DefaultGrainAbsorptionLitersPerKg)
    {
        if (grainAbsorptionLitersPerKg < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(grainAbsorptionLitersPerKg));
        }

        _grainAbsorptionLitersPerKg = grainAbsorptionLitersPerKg;
    }

    public MaltBillPlan Calculate(
        decimal preBoilOgPlato,
        decimal preBoilVolumeL,
        decimal mashEfficiency,
        IReadOnlyCollection<MaltBillInput> malts)
    {
        ArgumentNullException.ThrowIfNull(malts);

        if (preBoilOgPlato <= 0 || preBoilOgPlato >= 100)
        {
            throw new ArgumentOutOfRangeException(nameof(preBoilOgPlato));
        }

        if (preBoilVolumeL <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(preBoilVolumeL));
        }

        if (mashEfficiency <= 0 || mashEfficiency > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(mashEfficiency));
        }

        if (malts.Any(malt => malt is null || string.IsNullOrWhiteSpace(malt.Name)))
        {
            throw new ArgumentException("Each malt input must have a name.", nameof(malts));
        }

        MaltShareValidator.Validate(malts
            .Select(malt => new MaltShare(malt.Name, malt.Percentage))
            .ToArray());

        if (malts.Any(malt => malt.ExtractPotential <= 0 || malt.ExtractPotential > 1))
        {
            throw new ArgumentOutOfRangeException(nameof(malts), "Extract potential must be greater than zero and at most 1.");
        }

        var weightedExtractPotential = malts.Sum(malt =>
            malt.Percentage / 100m * malt.ExtractPotential);

        var requiredExtractPerLiter = preBoilOgPlato / 100m;
        var extractPerKgAtEfficiency = mashEfficiency * weightedExtractPotential;
        var convergenceRatio = requiredExtractPerLiter * _grainAbsorptionLitersPerKg
            / extractPerKgAtEfficiency;

        if (convergenceRatio >= 1)
        {
            throw new ArgumentException("The inputs do not produce a convergent malt bill.");
        }

        var totalMaltKg = 0m;
        for (var iteration = 0; iteration < MaximumIterations; iteration++)
        {
            var mashLossL = totalMaltKg * _grainAbsorptionLitersPerKg;
            var extractRequired = requiredExtractPerLiter * (preBoilVolumeL + mashLossL);
            var updatedTotalMaltKg = extractRequired / extractPerKgAtEfficiency;

            if (Math.Abs(updatedTotalMaltKg - totalMaltKg) <= ConvergenceToleranceKg)
            {
                return CreatePlan(updatedTotalMaltKg, malts);
            }

            totalMaltKg = updatedTotalMaltKg;
        }

        throw new InvalidOperationException(
            $"Malt bill calculation did not converge within {MaximumIterations} iterations.");
    }

    private MaltBillPlan CreatePlan(
        decimal totalMaltKg,
        IReadOnlyCollection<MaltBillInput> malts)
    {
        var items = malts
            .Select(malt => new MaltBillItem(
                malt.Name,
                malt.Percentage,
                totalMaltKg * malt.Percentage / 100m))
            .ToArray();

        return new MaltBillPlan(
            totalMaltKg,
            totalMaltKg * _grainAbsorptionLitersPerKg,
            items);
    }
}
