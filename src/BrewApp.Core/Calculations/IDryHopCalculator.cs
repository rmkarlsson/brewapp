using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public interface IDryHopCalculator
{
    IReadOnlyList<DryHopPlanItem> Calculate(
        decimal volumeIntoFermenterL,
        IReadOnlyCollection<DryHopAddition> additions);
}
