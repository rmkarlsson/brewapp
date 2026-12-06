using BrewApp.Api.Contracts;

namespace BrewApp.Api.Services;

internal interface IRecipeService
{
    Task<IReadOnlyList<RecipeResponse>> GetAllAsync(string ownerId, CancellationToken cancellationToken);

    Task<RecipeResponse?> GetAsync(Guid recipeId, string ownerId, CancellationToken cancellationToken);

    Task<RecipeResponse> CreateAsync(
        RecipeDraftRequest draft,
        string ownerId,
        CancellationToken cancellationToken);

    Task<RecipeResponse?> SaveDraftAsync(
        Guid recipeId,
        RecipeDraftRequest draft,
        string ownerId,
        CancellationToken cancellationToken);

    Task<RecipeVersionResponse?> FreezeAsync(
        Guid recipeId,
        string ownerId,
        CancellationToken cancellationToken);

    Task<RecipeVersionResponse?> GetVersionAsync(
        Guid recipeId,
        int versionNumber,
        string ownerId,
        CancellationToken cancellationToken);
}
