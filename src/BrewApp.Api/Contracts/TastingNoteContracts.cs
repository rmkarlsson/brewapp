using System.ComponentModel.DataAnnotations;

namespace BrewApp.Api.Contracts;

public sealed record CreateTastingNoteRequest
{
    [Range(typeof(decimal), "0.001", "99.999")]
    public decimal? FinalGravityPlato { get; init; }

    [Range(typeof(decimal), "0", "14")]
    public decimal? Ph { get; init; }

    [StringLength(4000)]
    public string? Aroma { get; init; }

    [StringLength(4000)]
    public string? Flavour { get; init; }

    [StringLength(4000)]
    public string? ColourAndAppearance { get; init; }

    [StringLength(4000)]
    public string? NextRecipeChanges { get; init; }
}

public sealed record TastingNoteResponse(
    Guid Id,
    Guid BrewSessionId,
    decimal? FinalGravityPlato,
    decimal? Ph,
    string? Aroma,
    string? Flavour,
    string? ColourAndAppearance,
    string? NextRecipeChanges,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
