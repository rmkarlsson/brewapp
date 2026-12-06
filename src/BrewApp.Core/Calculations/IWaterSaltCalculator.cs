using BrewApp.Core.Profiles;
using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public interface IWaterSaltCalculator
{
    SaltAdditionPlan Calculate(
        WaterProfile sourceWater,
        WaterProfile targetWater,
        IReadOnlyCollection<SaltSelection> saltSelections,
        IReadOnlyCollection<SaltProfile> saltCatalog,
        decimal waterVolumeL);
}
