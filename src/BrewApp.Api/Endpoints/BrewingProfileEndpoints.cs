using System.Security.Claims;
using BrewApp.Api.Contracts;
using BrewApp.Api.Data;
using BrewApp.Api.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace BrewApp.Api.Endpoints;

internal static class BrewingProfileEndpoints
{
    internal static RouteGroupBuilder MapBrewingProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var systems = endpoints.MapGroup("/api/v1/system-profiles")
            .WithTags("Brewing profiles")
            .RequireAuthorization();

        systems.MapGet(
                "",
                async (
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewingProfileService service,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await service.GetSystemProfilesAsync(
                        GetUserId(user, userManager),
                        cancellationToken)))
            .WithName("GetSystemProfiles")
            .WithSummary("List the current user's brewing systems")
            .WithDescription("Returns only system profiles owned by the authenticated user.")
            .Produces<IReadOnlyList<SystemProfileResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        systems.MapGet(
                "/{id:guid}",
                async Task<Results<Ok<SystemProfileResponse>, NotFound>> (
                    Guid id,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewingProfileService service,
                    CancellationToken cancellationToken) =>
                {
                    var profile = await service.GetSystemProfileAsync(
                        id,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return profile is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(profile);
                })
            .WithName("GetSystemProfile")
            .WithSummary("Get one of the current user's brewing systems")
            .WithDescription("Returns a system profile owned by the authenticated user.")
            .Produces<SystemProfileResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        systems.MapPost(
                "",
                async Task<Created<SystemProfileResponse>> (
                    CreateSystemProfileRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewingProfileService service,
                    CancellationToken cancellationToken) =>
                {
                    var profile = await service.CreateSystemProfileAsync(
                        request,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return TypedResults.Created($"/api/v1/system-profiles/{profile.Id}", profile);
                })
            .WithName("CreateSystemProfile")
            .WithSummary("Create a brewing system profile")
            .WithDescription("Creates a system profile owned by the authenticated user.")
            .Produces<SystemProfileResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized);

        systems.MapPut(
                "/{id:guid}",
                async Task<Results<Ok<SystemProfileResponse>, NotFound>> (
                    Guid id,
                    UpdateSystemProfileRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewingProfileService service,
                    CancellationToken cancellationToken) =>
                {
                    var profile = await service.UpdateSystemProfileAsync(
                        id,
                        request,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return profile is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(profile);
                })
            .WithName("UpdateSystemProfile")
            .WithSummary("Update a brewing system profile")
            .WithDescription("Updates a system profile owned by the authenticated user.")
            .Produces<SystemProfileResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized);

        var water = endpoints.MapGroup("/api/v1/water-profiles")
            .WithTags("Brewing profiles")
            .RequireAuthorization();

        water.MapGet(
                "",
                async (
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewingProfileService service,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await service.GetWaterProfilesAsync(
                        GetUserId(user, userManager),
                        cancellationToken)))
            .WithName("GetWaterProfiles")
            .WithSummary("List the current user's water profiles")
            .WithDescription("Returns only water profiles owned by the authenticated user.")
            .Produces<IReadOnlyList<WaterProfileResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        water.MapGet(
                "/{id:guid}",
                async Task<Results<Ok<WaterProfileResponse>, NotFound>> (
                    Guid id,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewingProfileService service,
                    CancellationToken cancellationToken) =>
                {
                    var profile = await service.GetWaterProfileAsync(
                        id,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return profile is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(profile);
                })
            .WithName("GetWaterProfile")
            .WithSummary("Get one of the current user's water profiles")
            .WithDescription("Returns a water profile owned by the authenticated user.")
            .Produces<WaterProfileResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        water.MapPost(
                "",
                async Task<Created<WaterProfileResponse>> (
                    CreateWaterProfileRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewingProfileService service,
                    CancellationToken cancellationToken) =>
                {
                    var profile = await service.CreateWaterProfileAsync(
                        request,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return TypedResults.Created($"/api/v1/water-profiles/{profile.Id}", profile);
                })
            .WithName("CreateWaterProfile")
            .WithSummary("Create a water profile")
            .WithDescription("Creates a water profile owned by the authenticated user.")
            .Produces<WaterProfileResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized);

        water.MapPut(
                "/{id:guid}",
                async Task<Results<Ok<WaterProfileResponse>, NotFound>> (
                    Guid id,
                    UpdateWaterProfileRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewingProfileService service,
                    CancellationToken cancellationToken) =>
                {
                    var profile = await service.UpdateWaterProfileAsync(
                        id,
                        request,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return profile is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(profile);
                })
            .WithName("UpdateWaterProfile")
            .WithSummary("Update a water profile")
            .WithDescription("Updates a water profile owned by the authenticated user.")
            .Produces<WaterProfileResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized);

        var mash = endpoints.MapGroup("/api/v1/mash-profiles")
            .WithTags("Brewing profiles")
            .RequireAuthorization();

        mash.MapGet(
                "",
                async (
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewingProfileService service,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await service.GetMashProfilesAsync(
                        GetUserId(user, userManager),
                        cancellationToken)))
            .WithName("GetMashProfiles")
            .Produces<IReadOnlyList<MashProfileResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        mash.MapGet(
                "/{id:guid}",
                async Task<Results<Ok<MashProfileResponse>, NotFound>> (
                    Guid id,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewingProfileService service,
                    CancellationToken cancellationToken) =>
                {
                    var profile = await service.GetMashProfileAsync(
                        id,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return profile is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(profile);
                })
            .WithName("GetMashProfile")
            .Produces<MashProfileResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        mash.MapPost(
                "",
                async Task<Created<MashProfileResponse>> (
                    CreateMashProfileRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewingProfileService service,
                    CancellationToken cancellationToken) =>
                {
                    var profile = await service.CreateMashProfileAsync(
                        request,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return TypedResults.Created($"/api/v1/mash-profiles/{profile.Id}", profile);
                })
            .WithName("CreateMashProfile")
            .Produces<MashProfileResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized);

        mash.MapPut(
                "/{id:guid}",
                async Task<Results<Ok<MashProfileResponse>, NotFound>> (
                    Guid id,
                    UpdateMashProfileRequest request,
                    ClaimsPrincipal user,
                    UserManager<ApplicationUser> userManager,
                    IBrewingProfileService service,
                    CancellationToken cancellationToken) =>
                {
                    var profile = await service.UpdateMashProfileAsync(
                        id,
                        request,
                        GetUserId(user, userManager),
                        cancellationToken);
                    return profile is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(profile);
                })
            .WithName("UpdateMashProfile")
            .Produces<MashProfileResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized);

        return systems;
    }

    private static string GetUserId(ClaimsPrincipal user, UserManager<ApplicationUser> userManager) =>
        userManager.GetUserId(user)
        ?? throw new InvalidOperationException("The authenticated user has no identifier.");
}
