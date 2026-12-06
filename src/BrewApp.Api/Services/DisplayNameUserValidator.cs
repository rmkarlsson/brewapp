using BrewApp.Api.Data;
using Microsoft.AspNetCore.Identity;

namespace BrewApp.Api.Services;

internal sealed class DisplayNameUserValidator : IUserValidator<ApplicationUser>
{
    public Task<IdentityResult> ValidateAsync(
        UserManager<ApplicationUser> manager,
        ApplicationUser user)
    {
        if (string.IsNullOrWhiteSpace(user.DisplayName))
        {
            return Task.FromResult(IdentityResult.Failed(new IdentityError
            {
                Code = nameof(ApplicationUser.DisplayName),
                Description = "A display name is required."
            }));
        }

        return Task.FromResult(IdentityResult.Success);
    }
}
