using System.Security.Claims;
using BrewApp.Api.Contracts;
using BrewApp.Api.Data;
using BrewApp.Api.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace BrewApp.Api.Endpoints;

internal static class TastingNoteEndpoints
{
    internal static RouteGroupBuilder MapTastingNoteEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/brew-sessions/{brewSessionId:guid}/tasting-note")
            .WithTags("Tasting notes")
            .RequireAuthorization();

        group.MapGet(
                "",
                async Task<Results<Ok<TastingNoteResponse>, NotFound>> (
                    Guid brewSessionId,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    ITastingNoteService service,
                    CancellationToken cancellationToken) =>
                {
                    var note = await service.GetAsync(
                        brewSessionId,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return note is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(note);
                })
            .Produces<TastingNoteResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost(
                "",
                async Task<Results<Created<TastingNoteResponse>, NotFound>> (
                    Guid brewSessionId,
                    CreateTastingNoteRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    ITastingNoteService service,
                    CancellationToken cancellationToken) =>
                {
                    var note = await service.CreateAsync(
                        brewSessionId,
                        request,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return TypedResults.Created(
                        $"/api/v1/brew-sessions/{brewSessionId}/tasting-note",
                        note);
                })
            .Produces<TastingNoteResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut(
                "",
                async Task<Results<Ok<TastingNoteResponse>, NotFound>> (
                    Guid brewSessionId,
                    CreateTastingNoteRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    ITastingNoteService service,
                    CancellationToken cancellationToken) =>
                {
                    var note = await service.UpdateAsync(
                        brewSessionId,
                        request,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return note is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(note);
                })
            .Produces<TastingNoteResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        return group;
    }

    private static string GetUserId(ClaimsPrincipal user, UserManager<ApplicationUser> userManager) =>
        userManager.GetUserId(user)
        ?? throw new InvalidOperationException("The authenticated user has no identifier.");
}
