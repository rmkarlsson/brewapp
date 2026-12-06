using BrewApp.Api.Contracts;

namespace BrewApp.Api.Services;

internal interface IRecipeCalculationService
{
    Task<RecipeCalculationResponse> CalculateAsync(
        RecipeCalculationRequest request,
        string ownerId,
        CancellationToken cancellationToken);
}
