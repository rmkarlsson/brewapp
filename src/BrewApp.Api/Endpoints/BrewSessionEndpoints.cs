using System.Security.Claims;
using BrewApp.Api.Contracts;
using BrewApp.Api.Data;
using BrewApp.Api.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace BrewApp.Api.Endpoints;

internal static class BrewSessionEndpoints
{
    internal static RouteGroupBuilder MapBrewSessionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/brew-sessions")
            .WithTags("Brew sessions")
            .RequireAuthorization();

        group.MapGet(
                "",
                async (
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewSessionService service,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await service.GetAllAsync(
                        GetUserId(user, userManager),
                        cancellationToken)))
            .Produces<IReadOnlyList<BrewSessionResponse>>(StatusCodes.Status200OK);

        group.MapGet(
                "/{id:guid}",
                async Task<Results<Ok<BrewSessionResponse>, NotFound>> (
                    Guid id,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewSessionService service,
                    CancellationToken cancellationToken) =>
                {
                    var session = await service.GetAsync(
                        id,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return session is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(session);
                })
            .Produces<BrewSessionResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost(
                "",
                async Task<Created<BrewSessionResponse>> (
                    CreateBrewSessionRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewSessionService service,
                    CancellationToken cancellationToken) =>
                {
                    var session = await service.CreateAsync(
                        request,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return TypedResults.Created(
                        $"/api/v1/brew-sessions/{session.Id}",
                        session);
                })
            .Produces<BrewSessionResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPut(
                "/{id:guid}",
                async Task<Results<Ok<BrewSessionResponse>, NotFound>> (
                    Guid id,
                    UpdateBrewSessionRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewSessionService service,
                    CancellationToken cancellationToken) =>
                {
                    var session = await service.UpdateAsync(
                        id,
                        request,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return session is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(session);
                })
            .Produces<BrewSessionResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        return group;
    }

    private static string GetUserId(ClaimsPrincipal user, UserManager<ApplicationUser> userManager) =>
        userManager.GetUserId(user)
        ?? throw new InvalidOperationException("The authenticated user has no identifier.");
}
