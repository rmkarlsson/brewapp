using BrewApp.Core.Profiles;
using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public sealed record RecipeCalculationContext(
    SystemProfile System,
    decimal MashEfficiency,
    IReadOnlyCollection<MaltCatalogEntry> MaltCatalog,
    IReadOnlyCollection<HopCatalogEntry> HopCatalog,
    WaterProfile SourceWater,
    WaterProfile TargetWater,
    IReadOnlyCollection<SaltProfile> SaltCatalog);
