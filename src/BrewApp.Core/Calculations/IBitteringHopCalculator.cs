namespace BrewApp.Core.Calculations;

public interface IBitteringHopCalculator
{
    IReadOnlyList<HopAdditionPlan> Calculate(
        decimal targetIbu,
        decimal wortVolumeL,
        decimal wortOgPlato,
        decimal totalBoilTimeMin,
        IReadOnlyCollection<HopAdditionInput> hops);
}
