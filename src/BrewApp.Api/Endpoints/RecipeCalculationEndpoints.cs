using BrewApp.Api.Contracts;
using BrewApp.Api.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BrewApp.Api.Endpoints;

internal static class RecipeCalculationEndpoints
{
    internal static RouteGroupBuilder MapRecipeCalculationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/recipe-calculations")
            .WithTags("Recipe calculations");

        group.MapPost(
                "",
                (RecipeCalculationRequest request,
                    IRecipeCalculationService service,
                    CancellationToken cancellationToken) =>
                {
                    var response = service.Calculate(request, cancellationToken);
                    return TypedResults.Ok(response);
                })
            .WithName("CalculateRecipe")
            .WithSummary("Preview calculated recipe quantities")
            .WithDescription("Calculates a draft recipe without saving it or creating a recipe version.")
            .Produces<RecipeCalculationResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return group;
    }
}
