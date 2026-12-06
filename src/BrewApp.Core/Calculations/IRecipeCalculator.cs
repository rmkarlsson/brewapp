using BrewApp.Core.Profiles;
using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public interface IRecipeCalculator
{
    BrewPlan Calculate(
        RecipeDraft recipe,
        SystemProfile system,
        decimal mashEfficiency,
        IReadOnlyCollection<MaltCatalogEntry> maltCatalog);
}
