using BrewApp.Api.Contracts;
using BrewApp.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace BrewApp.Api.Endpoints;

internal static class RegistrationEndpoints
{
    internal static RouteHandlerBuilder MapRegistrationEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost(
                "/api/v1/auth/register",
                async Task<Results<Ok, ValidationProblem>> (
                    RegisterAccountRequest request,
                    UserManager<ApplicationUser> userManager,
                    CancellationToken cancellationToken) =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var user = new ApplicationUser
                    {
                        DisplayName = request.Name.Trim(),
                        Email = request.Email,
                        UserName = request.Email
                    };
                    var result = await userManager.CreateAsync(user, request.Password);
                    cancellationToken.ThrowIfCancellationRequested();

                    if (result.Succeeded)
                    {
                        return TypedResults.Ok();
                    }

                    var errors = result.Errors
                        .GroupBy(error => error.Code)
                        .ToDictionary(
                            group => group.Key,
                            group => group.Select(error => error.Description).ToArray());

                    return TypedResults.ValidationProblem(errors);
                })
            .WithName("RegisterAccount")
            .WithSummary("Create an account with a name, email, and password")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);
}
