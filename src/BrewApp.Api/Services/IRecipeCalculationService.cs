using BrewApp.Api.Contracts;

namespace BrewApp.Api.Services;

internal interface IRecipeCalculationService
{
    RecipeCalculationResponse Calculate(
        RecipeCalculationRequest request,
        CancellationToken cancellationToken);
}
