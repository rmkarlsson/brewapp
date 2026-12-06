using Microsoft.AspNetCore.Identity;

namespace BrewApp.Api.Data;

/// <summary>Identity account with a brewer-facing display name.</summary>
public sealed class ApplicationUser : IdentityUser
{
    /// <summary>The name shown for this account.</summary>
    public string DisplayName { get; set; } = string.Empty;
}
