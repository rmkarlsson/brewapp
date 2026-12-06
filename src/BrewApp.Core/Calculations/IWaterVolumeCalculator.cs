namespace BrewApp.Core.Calculations;

public interface IWaterVolumeCalculator
{
    WaterVolumePlan Calculate(RecipeVolumePlan volumes, MaltBillPlan maltBill);
}
