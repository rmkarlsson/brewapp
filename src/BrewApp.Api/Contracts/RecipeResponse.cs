namespace BrewApp.Api.Contracts;

/// <summary>Recipe draft and immutable versions owned by the authenticated user.</summary>
public sealed record RecipeResponse(
    Guid Id,
    string Name,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    RecipeDraftResponse? Draft,
    IReadOnlyList<RecipeVersionSummaryResponse> Versions);

/// <summary>Summary of an immutable recipe version.</summary>
public sealed record RecipeVersionSummaryResponse(
    int VersionNumber,
    DateTimeOffset FrozenAt);

/// <summary>One immutable recipe version and its saved recipe values.</summary>
public sealed record RecipeVersionResponse(
    Guid RecipeId,
    int VersionNumber,
    DateTimeOffset FrozenAt,
    RecipeDraftResponse Recipe,
    RecipeProfileSnapshotResponse? ProfileSnapshot);

/// <summary>Editable recipe values, stored as ingredient shares and targets.</summary>
public sealed record RecipeDraftResponse(
    string Name,
    decimal BatchSizeL,
    decimal BoilTimeMin,
    decimal TargetOgPlato,
    decimal TargetIbu,
    Guid? SystemProfileId,
    Guid? SourceWaterProfileId,
    Guid? TargetWaterProfileId,
    Guid? MashProfileId,
    IReadOnlyList<MaltShareResponse> MashFermentables,
    IReadOnlyList<BoilHopShareResponse> BoilHops,
    IReadOnlyList<RecipeDryHopResponse> DryHops,
    IReadOnlyList<SaltSelectionResponse> SaltSelections);

/// <summary>A fermentable ingredient percentage in the recipe.</summary>
public sealed record MaltShareResponse(string Name, decimal Percentage);

/// <summary>A bittering hop's share of target IBU and boil duration.</summary>
public sealed record BoilHopShareResponse(string Name, decimal IbuPercentage, decimal BoilTimeMin);

/// <summary>A dry-hop dosage and contact time.</summary>
public sealed record RecipeDryHopResponse(string Name, decimal GramsPerLiter, decimal ContactTimeDays);

/// <summary>The salt selected to adjust a target water ion.</summary>
public sealed record SaltSelectionResponse(string IonName, string SaltName);
