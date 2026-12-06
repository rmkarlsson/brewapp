using System.Security.Claims;
using BrewApp.Api.Contracts;
using BrewApp.Api.Data;
using BrewApp.Api.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace BrewApp.Api.Endpoints;

internal static class RecipeCalculationEndpoints
{
    internal static RouteGroupBuilder MapRecipeCalculationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/recipe-calculations")
            .WithTags("Recipe calculations")
            .RequireAuthorization();

        group.MapPost(
                "",
                async Task<Ok<RecipeCalculationResponse>> (
                    RecipeCalculationRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IRecipeCalculationService service,
                    CancellationToken cancellationToken) =>
                {
                    return TypedResults.Ok(await service.CalculateAsync(
                        request,
                        userManager.GetUserId(user)
                            ?? throw new InvalidOperationException("The authenticated user has no identifier."),
                        cancellationToken));
                })
            .WithName("CalculateRecipe")
            .WithSummary("Preview calculated recipe quantities")
            .WithDescription("Calculates a draft recipe without saving it or creating a recipe version.")
            .Produces<RecipeCalculationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return group;
    }
}
