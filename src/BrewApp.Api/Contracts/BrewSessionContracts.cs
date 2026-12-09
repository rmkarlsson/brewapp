using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace BrewApp.Api.Contracts;

public sealed record CreateBrewSessionRequest
{
    [Required]
    public required Guid RecipeId { get; init; }

    [Range(1, int.MaxValue)]
    public required int RecipeVersionNumber { get; init; }

    [Required]
    public required DateTimeOffset BrewedAt { get; init; }

    [Range(typeof(decimal), "0", "100000")]
    public required decimal InitialAcidAddedMl { get; init; }

    [StringLength(4000)]
    public string? BrewdayComment { get; init; }

    [Required, ValidateEnumeratedItems]
    public required List<PhMeasurementRequest> PhMeasurements { get; init; }

    [ValidateObjectMembers]
    public PostMashMeasurementRequest? PostMash { get; init; }

    [ValidateObjectMembers]
    public PostBoilMeasurementRequest? PostBoil { get; init; }
}

public sealed record UpdateBrewSessionRequest
{
    [Required]
    public required DateTimeOffset BrewedAt { get; init; }

    [Range(typeof(decimal), "0", "100000")]
    public required decimal InitialAcidAddedMl { get; init; }

    [StringLength(4000)]
    public string? BrewdayComment { get; init; }

    [Required, ValidateEnumeratedItems]
    public required List<PhMeasurementRequest> PhMeasurements { get; init; }

    [ValidateObjectMembers]
    public PostMashMeasurementRequest? PostMash { get; init; }

    [ValidateObjectMembers]
    public PostBoilMeasurementRequest? PostBoil { get; init; }
}

public sealed record PhMeasurementRequest
{
    [Range(typeof(decimal), "0", "14")]
    public required decimal Ph { get; init; }

    [Required, RegularExpression("^(mash|boil)$")]
    public required string Phase { get; init; }

    [Range(typeof(decimal), "0", "10080")]
    public required decimal MinutesIntoPhase { get; init; }

    [Range(typeof(decimal), "0", "100000")]
    public decimal? AcidAddedMl { get; init; }
}

public sealed record PostMashMeasurementRequest
{
    [Range(typeof(decimal), "0.001", "10000")]
    public required decimal VolumeL { get; init; }

    [Range(typeof(decimal), "0.001", "99.999")]
    public required decimal OgPlato { get; init; }
}

public sealed record PostBoilMeasurementRequest
{
    [Range(typeof(decimal), "0.001", "10000")]
    public required decimal VolumeL { get; init; }

    [Range(typeof(decimal), "0.001", "99.999")]
    public required decimal OgPlato { get; init; }
}

public sealed record BrewSessionResponse(
    Guid Id,
    Guid RecipeId,
    int RecipeVersionNumber,
    DateTimeOffset BrewedAt,
    IReadOnlyList<PhMeasurementResponse> PhMeasurements,
    decimal InitialAcidAddedMl,
    decimal TotalAcidAddedMl,
    string? BrewdayComment,
    PostMashMeasurementResponse? PostMash,
    PostBoilMeasurementResponse? PostBoil,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record PhMeasurementResponse(
    decimal Ph,
    string Phase,
    decimal MinutesIntoPhase,
    decimal? AcidAddedMl);

public sealed record PostMashMeasurementResponse(decimal VolumeL, decimal OgPlato);

public sealed record PostBoilMeasurementResponse(decimal VolumeL, decimal OgPlato);
