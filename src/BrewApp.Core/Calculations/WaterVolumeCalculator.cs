namespace BrewApp.Core.Calculations;

public sealed class WaterVolumeCalculator : IWaterVolumeCalculator
{
    public WaterVolumePlan Calculate(RecipeVolumePlan volumes, MaltBillPlan maltBill)
    {
        ArgumentNullException.ThrowIfNull(volumes);
        ArgumentNullException.ThrowIfNull(maltBill);

        if (volumes.PreBoilVolumeL <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(volumes), "Pre-boil volume must be greater than zero.");
        }

        if (maltBill.GrainAbsorptionLossL < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maltBill), "Grain absorption loss cannot be negative.");
        }

        return new WaterVolumePlan(volumes.PreBoilVolumeL + maltBill.GrainAbsorptionLossL);
    }
}
