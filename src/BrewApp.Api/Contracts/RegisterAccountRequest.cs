using System.ComponentModel.DataAnnotations;

namespace BrewApp.Api.Contracts;

/// <summary>Information required to create a named user account.</summary>
public sealed record RegisterAccountRequest
{
    /// <summary>The name shown for the account.</summary>
    [Required, StringLength(100, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>The account email address, also used to sign in.</summary>
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    /// <summary>The account password.</summary>
    [Required, StringLength(100, MinimumLength = 12)]
    public required string Password { get; init; }
}
