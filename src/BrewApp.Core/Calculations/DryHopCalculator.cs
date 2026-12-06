using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public sealed class DryHopCalculator : IDryHopCalculator
{
    public IReadOnlyList<DryHopPlanItem> Calculate(
        decimal volumeIntoFermenterL,
        IReadOnlyCollection<DryHopAddition> additions)
    {
        ArgumentNullException.ThrowIfNull(additions);

        if (volumeIntoFermenterL <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(volumeIntoFermenterL));
        }

        if (additions.Any(addition =>
                addition is null
                || string.IsNullOrWhiteSpace(addition.Name)
                || addition.GramsPerLiter <= 0
                || addition.ContactTimeDays <= 0))
        {
            throw new ArgumentException(
                "Each dry hop must have a name, positive g/L dosage and positive contact time.",
                nameof(additions));
        }

        return additions
            .Select(addition => new DryHopPlanItem(
                addition.Name,
                addition.GramsPerLiter,
                addition.ContactTimeDays,
                addition.GramsPerLiter * volumeIntoFermenterL))
            .ToArray();
    }
}
