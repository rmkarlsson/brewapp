using System.ComponentModel.DataAnnotations;

namespace BrewApp.Api.Contracts;

/// <summary>Fermentable ingredient listed in the shared catalog.</summary>
public sealed record FermentableResponse(
    Guid Id,
    string Name,
    decimal ExtractPercent,
    decimal ColorEbc);

/// <summary>Request to add a fermentable ingredient to the shared catalog.</summary>
public sealed record CreateFermentableRequest
{
    /// <summary>Ingredient name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Extract potential, expressed as a fraction greater than zero and at most one.</summary>
    [Range(typeof(decimal), "0.001", "1")]
    public required decimal ExtractPercent { get; init; }

    /// <summary>Color in EBC.</summary>
    [Range(typeof(decimal), "0", "10000")]
    public required decimal ColorEbc { get; init; }
}

/// <summary>Hop listed in the shared catalog.</summary>
public sealed record HopResponse(
    Guid Id,
    string Name,
    decimal AlphaAcidFraction,
    string? Comment);

/// <summary>Request to add a hop to the shared catalog.</summary>
public sealed record CreateHopRequest
{
    /// <summary>Hop name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Alpha-acid fraction, expressed as a fraction greater than zero and at most one.</summary>
    [Range(typeof(decimal), "0.001", "1")]
    public required decimal AlphaAcidFraction { get; init; }

    /// <summary>Optional note about this hop entry.</summary>
    [StringLength(1000)]
    public string? Comment { get; init; }
}
