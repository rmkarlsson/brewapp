using BrewApp.Api.Contracts;
using BrewApp.Api.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BrewApp.Api.Endpoints;

internal static class IngredientCatalogEndpoints
{
    internal static RouteGroupBuilder MapIngredientCatalogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/ingredients")
            .WithTags("Ingredient catalog");

        group.MapGet(
                "/fermentables",
                async (IIngredientCatalogService service, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await service.GetFermentablesAsync(cancellationToken)))
            .WithName("GetFermentables")
            .WithSummary("List fermentable ingredients")
            .WithDescription("Returns the shared catalog of malts, sugars and other fermentables.")
            .Produces<IReadOnlyList<FermentableResponse>>(StatusCodes.Status200OK);

        group.MapGet(
                "/fermentables/{id:guid}",
                async Task<Results<Ok<FermentableResponse>, NotFound>> (
                    Guid id,
                    IIngredientCatalogService service,
                    CancellationToken cancellationToken) =>
                {
                    var item = await service.GetFermentableAsync(id, cancellationToken);
                    return item is null ? TypedResults.NotFound() : TypedResults.Ok(item);
                })
            .WithName("GetFermentable")
            .WithSummary("Get a fermentable ingredient")
            .Produces<FermentableResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost(
                "/fermentables",
                async Task<Created<FermentableResponse>> (
                    CreateFermentableRequest request,
                    IIngredientCatalogService service,
                    CancellationToken cancellationToken) =>
                {
                    var item = await service.AddFermentableAsync(request, cancellationToken);
                    return TypedResults.Created($"/api/v1/ingredients/fermentables/{item.Id}", item);
                })
            .RequireAuthorization()
            .WithName("AddFermentable")
            .WithSummary("Add a fermentable ingredient")
            .Produces<FermentableResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet(
                "/hops",
                async (IIngredientCatalogService service, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await service.GetHopsAsync(cancellationToken)))
            .WithName("GetHops")
            .WithSummary("List hops")
            .WithDescription("Returns the shared hop catalog and their alpha-acid values.")
            .Produces<IReadOnlyList<HopResponse>>(StatusCodes.Status200OK);

        group.MapGet(
                "/hops/{id:guid}",
                async Task<Results<Ok<HopResponse>, NotFound>> (
                    Guid id,
                    IIngredientCatalogService service,
                    CancellationToken cancellationToken) =>
                {
                    var item = await service.GetHopAsync(id, cancellationToken);
                    return item is null ? TypedResults.NotFound() : TypedResults.Ok(item);
                })
            .WithName("GetHop")
            .WithSummary("Get a hop")
            .Produces<HopResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost(
                "/hops",
                async Task<Created<HopResponse>> (
                    CreateHopRequest request,
                    IIngredientCatalogService service,
                    CancellationToken cancellationToken) =>
                {
                    var item = await service.AddHopAsync(request, cancellationToken);
                    return TypedResults.Created($"/api/v1/ingredients/hops/{item.Id}", item);
                })
            .RequireAuthorization()
            .WithName("AddHop")
            .WithSummary("Add a hop")
            .Produces<HopResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return group;
    }
}
