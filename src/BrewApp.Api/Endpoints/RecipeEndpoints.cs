using System.Security.Claims;
using BrewApp.Api.Contracts;
using BrewApp.Api.Data;
using BrewApp.Api.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace BrewApp.Api.Endpoints;

internal static class RecipeEndpoints
{
    internal static RouteGroupBuilder MapRecipeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/recipes")
            .WithTags("Recipes")
            .RequireAuthorization();

        group.MapGet(
                "",
                async (
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IRecipeService service,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await service.GetAllAsync(
                        GetUserId(user, userManager),
                        cancellationToken)))
            .WithName("GetRecipes")
            .WithSummary("List the current user's recipes")
            .Produces<IReadOnlyList<RecipeResponse>>(StatusCodes.Status200OK);

        group.MapGet(
                "/{recipeId:guid}",
                async Task<Results<Ok<RecipeResponse>, NotFound>> (
                    Guid recipeId,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IRecipeService service,
                    CancellationToken cancellationToken) =>
                {
                    var recipe = await service.GetAsync(
                        recipeId,
                        GetUserId(user, userManager),
                        cancellationToken);

                    return recipe is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(recipe);
                })
            .WithName("GetRecipe")
            .WithSummary("Get a recipe draft and its frozen version history")
            .Produces<RecipeResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost(
                "",
                async Task<Created<RecipeResponse>> (
                    RecipeDraftRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IRecipeService service,
                    CancellationToken cancellationToken) =>
                {
                    var recipe = await service.CreateAsync(
                        request,
                        GetUserId(user, userManager),
                        cancellationToken);

                    return TypedResults.Created($"/api/v1/recipes/{recipe.Id}", recipe);
                })
            .WithName("CreateRecipe")
            .WithSummary("Create a recipe with an editable draft")
            .Produces<RecipeResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPut(
                "/{recipeId:guid}/draft",
                async Task<Results<Ok<RecipeResponse>, NotFound>> (
                    Guid recipeId,
                    RecipeDraftRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IRecipeService service,
                    CancellationToken cancellationToken) =>
                {
                    var recipe = await service.SaveDraftAsync(
                        recipeId,
                        request,
                        GetUserId(user, userManager),
                        cancellationToken);

                    return recipe is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(recipe);
                })
            .WithName("SaveRecipeDraft")
            .WithSummary("Create or update the editable recipe draft")
            .Produces<RecipeResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost(
                "/{recipeId:guid}/freeze",
                async Task<Results<Created<RecipeVersionResponse>, NotFound>> (
                    Guid recipeId,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IRecipeService service,
                    CancellationToken cancellationToken) =>
                {
                    var version = await service.FreezeAsync(
                        recipeId,
                        GetUserId(user, userManager),
                        cancellationToken);

                    return version is null
                        ? TypedResults.NotFound()
                        : TypedResults.Created(
                            $"/api/v1/recipes/{recipeId}/versions/{version.VersionNumber}",
                            version);
                })
            .WithName("FreezeRecipeDraft")
            .WithSummary("Freeze the current draft as the next immutable recipe version")
            .Produces<RecipeVersionResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet(
                "/{recipeId:guid}/versions/{versionNumber:int}",
                async Task<Results<Ok<RecipeVersionResponse>, NotFound>> (
                    Guid recipeId,
                    int versionNumber,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IRecipeService service,
                    CancellationToken cancellationToken) =>
                {
                    var version = await service.GetVersionAsync(
                        recipeId,
                        versionNumber,
                        GetUserId(user, userManager),
                        cancellationToken);

                    return version is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(version);
                })
            .WithName("GetRecipeVersion")
            .WithSummary("Get an immutable recipe version")
            .Produces<RecipeVersionResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return group;
    }

    private static string GetUserId(ClaimsPrincipal user, UserManager<ApplicationUser> userManager) =>
        userManager.GetUserId(user)
        ?? throw new InvalidOperationException("The authenticated user has no identifier.");
}
