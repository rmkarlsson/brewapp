namespace BrewApp.Api.Contracts;

/// <summary>Calculated preview of a recipe, including required ingredient and water amounts.</summary>
public sealed record RecipeCalculationResponse(
    RecipeVolumesResponse Volumes,
    MaltBillResponse MashMaltBill,
    IReadOnlyList<HopAdditionResponse> BoilHops,
    IReadOnlyList<DryHopAdditionResponse> DryHops,
    decimal TotalWaterL,
    IReadOnlyList<SaltAdditionResponse> SaltAdditions);

/// <summary>Calculated volumes and gravity for the brew.</summary>
public sealed record RecipeVolumesResponse(
    decimal VolumeIntoFermenterL,
    decimal PostBoilVolumeL,
    decimal BoilOffL,
    decimal PreBoilVolumeL,
    decimal PreBoilOgPlato);

/// <summary>Calculated mash malt bill.</summary>
public sealed record MaltBillResponse(
    decimal TotalAmountKg,
    decimal GrainAbsorptionLossL,
    IReadOnlyList<MaltAmountResponse> Items);

/// <summary>Calculated amount for one fermentable ingredient.</summary>
public sealed record MaltAmountResponse(
    string Name,
    decimal Percentage,
    decimal AmountKg);

/// <summary>Calculated amount for one bittering hop addition.</summary>
public sealed record HopAdditionResponse(
    string Name,
    decimal IbuPercentage,
    decimal BoilTimeMin,
    decimal AmountG);

/// <summary>Calculated dry-hop amount and contact time.</summary>
public sealed record DryHopAdditionResponse(
    string Name,
    decimal GramsPerLiter,
    decimal ContactTimeDays,
    decimal AmountG);

/// <summary>Calculated salt amount for one target ion.</summary>
public sealed record SaltAdditionResponse(
    string IonName,
    string SaltName,
    decimal AmountG);
