using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace BrewApp.Api.Contracts;

/// <summary>System profile owned by a user.</summary>
public sealed record SystemProfileResponse(
    Guid Id,
    string Name,
    decimal MinMashVolumeL,
    decimal MaxGrainPerMashKg,
    decimal BoilOffLitersPerHour,
    decimal TrubLossLiters,
    decimal MashEfficiency,
    decimal BoilerDiameterMm,
    decimal SystemWeightKg,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Input for creating a brewing system profile.</summary>
public sealed record CreateSystemProfileRequest
{
    /// <summary>Profile name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Minimum practical mash volume in liters.</summary>
    [Range(typeof(decimal), "0.001", "10000")]
    public required decimal MinMashVolumeL { get; init; }

    /// <summary>Maximum grain mass per mash in kilograms.</summary>
    [Range(typeof(decimal), "0.001", "1000")]
    public required decimal MaxGrainPerMashKg { get; init; }

    /// <summary>Boil-off volume per hour in liters.</summary>
    [Range(typeof(decimal), "0", "1000")]
    public required decimal BoilOffLitersPerHour { get; init; }

    /// <summary>Trub and dead-space loss in liters.</summary>
    [Range(typeof(decimal), "0", "1000")]
    public required decimal TrubLossLiters { get; init; }

    /// <summary>Mash efficiency estimate as a fraction greater than zero and at most one.</summary>
    [Range(typeof(decimal), "0.001", "1")]
    public required decimal MashEfficiency { get; init; }

    /// <summary>Boiler diameter in millimeters.</summary>
    [Range(typeof(decimal), "0.001", "10000")]
    public required decimal BoilerDiameterMm { get; init; }

    /// <summary>System weight in kilograms.</summary>
    [Range(typeof(decimal), "0.001", "10000")]
    public required decimal SystemWeightKg { get; init; }
}

/// <summary>Input for updating a brewing system profile.</summary>
public sealed record UpdateSystemProfileRequest
{
    /// <summary>Profile name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Minimum practical mash volume in liters.</summary>
    [Range(typeof(decimal), "0.001", "10000")]
    public required decimal MinMashVolumeL { get; init; }

    /// <summary>Maximum grain mass per mash in kilograms.</summary>
    [Range(typeof(decimal), "0.001", "1000")]
    public required decimal MaxGrainPerMashKg { get; init; }

    /// <summary>Boil-off volume per hour in liters.</summary>
    [Range(typeof(decimal), "0", "1000")]
    public required decimal BoilOffLitersPerHour { get; init; }

    /// <summary>Trub and dead-space loss in liters.</summary>
    [Range(typeof(decimal), "0", "1000")]
    public required decimal TrubLossLiters { get; init; }

    /// <summary>Mash efficiency estimate as a fraction greater than zero and at most one.</summary>
    [Range(typeof(decimal), "0.001", "1")]
    public required decimal MashEfficiency { get; init; }

    /// <summary>Boiler diameter in millimeters.</summary>
    [Range(typeof(decimal), "0.001", "10000")]
    public required decimal BoilerDiameterMm { get; init; }

    /// <summary>System weight in kilograms.</summary>
    [Range(typeof(decimal), "0.001", "10000")]
    public required decimal SystemWeightKg { get; init; }
}

/// <summary>Water profile owned by a user.</summary>
public sealed record WaterProfileResponse(
    Guid Id,
    string Name,
    IReadOnlyList<WaterIonLevelResponse> Ions,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Input for creating a water profile.</summary>
public sealed record CreateWaterProfileRequest
{
    /// <summary>Profile name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Ion concentrations in milligrams per liter.</summary>
    [Required, MinLength(1), ValidateEnumeratedItems]
    public required List<WaterIonLevelRequest> Ions { get; init; }
}

/// <summary>Input for updating a water profile.</summary>
public sealed record UpdateWaterProfileRequest
{
    /// <summary>Profile name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Ion concentrations in milligrams per liter.</summary>
    [Required, MinLength(1), ValidateEnumeratedItems]
    public required List<WaterIonLevelRequest> Ions { get; init; }
}

/// <summary>Ion concentration returned for a water profile.</summary>
public sealed record WaterIonLevelResponse(string IonName, decimal AmountMgPerL);

/// <summary>Frozen system and water profile values used by a recipe version.</summary>
public sealed record RecipeProfileSnapshotResponse(
    SystemProfileSnapshotResponse System,
    WaterProfileSnapshotResponse SourceWater,
    WaterProfileSnapshotResponse TargetWater);

/// <summary>System profile values frozen with a recipe version.</summary>
public sealed record SystemProfileSnapshotResponse(
    Guid ProfileId,
    string Name,
    decimal MinMashVolumeL,
    decimal MaxGrainPerMashKg,
    decimal BoilOffLitersPerHour,
    decimal TrubLossLiters,
    decimal MashEfficiency,
    decimal BoilerDiameterMm,
    decimal SystemWeightKg);

/// <summary>Water profile values frozen with a recipe version.</summary>
public sealed record WaterProfileSnapshotResponse(
    Guid ProfileId,
    string Name,
    IReadOnlyList<WaterIonLevelResponse> Ions);
