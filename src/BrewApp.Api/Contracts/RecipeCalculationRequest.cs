using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace BrewApp.Api.Contracts;

/// <summary>Input for previewing a recipe calculation without saving the recipe.</summary>
public sealed record RecipeCalculationRequest
{
    /// <summary>The editable recipe values to calculate.</summary>
    [Required, ValidateObjectMembers]
    public required RecipeDraftRequest Recipe { get; init; }

    /// <summary>The system, ingredient, water and efficiency data used for this calculation.</summary>
    [Required, ValidateObjectMembers]
    public required CalculationContextRequest Context { get; init; }
}

/// <summary>Recipe fields used by the calculation preview.</summary>
public sealed record RecipeDraftRequest
{
    /// <summary>The recipe name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Target volume into the fermenter, in liters.</summary>
    [Range(typeof(decimal), "0.001", "10000")]
    public required decimal BatchSizeL { get; init; }

    /// <summary>Total boil duration, in minutes.</summary>
    [Range(typeof(decimal), "0", "1440")]
    public required decimal BoilTimeMin { get; init; }

    /// <summary>Target original gravity, in degrees Plato.</summary>
    [Range(typeof(decimal), "0.001", "99.999")]
    public required decimal TargetOgPlato { get; init; }

    /// <summary>Target bitterness, in IBU.</summary>
    [Range(typeof(decimal), "0", "500")]
    public required decimal TargetIbu { get; init; }

    /// <summary>Malt ingredients and their shares of total malt weight.</summary>
    [Required, MinLength(1), ValidateEnumeratedItems]
    public required List<MaltShareRequest> MashFermentables { get; init; }

    /// <summary>Bittering hop additions and their shares of target IBU.</summary>
    [Required, ValidateEnumeratedItems]
    public required List<BoilHopShareRequest> BoilHops { get; init; }

    /// <summary>Dry-hop additions dosed in grams per liter.</summary>
    [Required, ValidateEnumeratedItems]
    public required List<DryHopAdditionRequest> DryHops { get; init; }

    /// <summary>The salt chosen to adjust each target water ion.</summary>
    [Required, ValidateEnumeratedItems]
    public required List<SaltSelectionRequest> SaltSelections { get; init; }
}

/// <summary>Calculation inputs that are not stored as recipe ingredient quantities.</summary>
public sealed record CalculationContextRequest
{
    /// <summary>The brewing system and its volume losses.</summary>
    [Required, ValidateObjectMembers]
    public required SystemProfileRequest System { get; init; }

    /// <summary>Mash efficiency estimate, expressed as a fraction from 0 to 1.</summary>
    [Range(typeof(decimal), "0.001", "1")]
    public required decimal MashEfficiency { get; init; }

    /// <summary>Fermentable ingredient data used to calculate extract.</summary>
    [Required, MinLength(1), ValidateEnumeratedItems]
    public required List<MaltCatalogEntryRequest> MaltCatalog { get; init; }

    /// <summary>Hop ingredient data used to calculate bitterness.</summary>
    [Required, ValidateEnumeratedItems]
    public required List<HopCatalogEntryRequest> HopCatalog { get; init; }

    /// <summary>Measured starting-water ion concentrations.</summary>
    [Required, ValidateObjectMembers]
    public required WaterProfileRequest SourceWater { get; init; }

    /// <summary>Desired water ion concentrations.</summary>
    [Required, ValidateObjectMembers]
    public required WaterProfileRequest TargetWater { get; init; }

    /// <summary>Available salts and their ion mass fractions.</summary>
    [Required, ValidateEnumeratedItems]
    public required List<SaltProfileRequest> SaltCatalog { get; init; }
}

/// <summary>A fermentable ingredient percentage in the recipe.</summary>
public sealed record MaltShareRequest
{
    /// <summary>Ingredient name, matching an item in the malt catalog.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Share of total grain weight, from greater than zero to 100.</summary>
    [Range(typeof(decimal), "0.001", "100")]
    public required decimal Percentage { get; init; }
}

/// <summary>A bittering hop's share of target IBU and boil duration.</summary>
public sealed record BoilHopShareRequest
{
    /// <summary>Hop name, matching an item in the hop catalog.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Share of target IBU, from greater than zero to 100.</summary>
    [Range(typeof(decimal), "0.001", "100")]
    public required decimal IbuPercentage { get; init; }

    /// <summary>Time in the boil, in minutes.</summary>
    [Range(typeof(decimal), "0.001", "1440")]
    public required decimal BoilTimeMin { get; init; }
}

/// <summary>A dry-hop dosage and contact time.</summary>
public sealed record DryHopAdditionRequest
{
    /// <summary>Hop name, matching an item in the hop catalog.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Dry-hop dosage, in grams per liter.</summary>
    [Range(typeof(decimal), "0.001", "1000")]
    public required decimal GramsPerLiter { get; init; }

    /// <summary>Contact time, in days.</summary>
    [Range(typeof(decimal), "0.001", "365")]
    public required decimal ContactTimeDays { get; init; }
}

/// <summary>The salt to use when adjusting a particular target ion.</summary>
public sealed record SaltSelectionRequest
{
    /// <summary>Ion name, matching an ion in the target water profile.</summary>
    [Required, StringLength(100, MinimumLength = 1)]
    public required string IonName { get; init; }

    /// <summary>Salt name, matching an item in the salt catalog.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string SaltName { get; init; }
}

/// <summary>A brewing system's volume-related properties.</summary>
public sealed record SystemProfileRequest
{
    /// <summary>System name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Boil-off volume per hour, in liters.</summary>
    [Range(typeof(decimal), "0", "1000")]
    public required decimal BoilOffLitersPerHour { get; init; }

    /// <summary>Trub and dead-space loss, in liters.</summary>
    [Range(typeof(decimal), "0", "1000")]
    public required decimal TrubLossLiters { get; init; }
}

/// <summary>A malt's extract potential from the ingredient catalog.</summary>
public sealed record MaltCatalogEntryRequest
{
    /// <summary>Malt name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Extract potential, expressed as a fraction from greater than zero to 1.</summary>
    [Range(typeof(decimal), "0.001", "1")]
    public required decimal ExtractPotential { get; init; }
}

/// <summary>A hop's alpha-acid fraction from the ingredient catalog.</summary>
public sealed record HopCatalogEntryRequest
{
    /// <summary>Hop name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Alpha-acid fraction, expressed from greater than zero to 1.</summary>
    [Range(typeof(decimal), "0.001", "1")]
    public required decimal AlphaAcidFraction { get; init; }
}

/// <summary>A water profile containing named ion concentrations.</summary>
public sealed record WaterProfileRequest
{
    /// <summary>Water profile name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Ion concentrations in milligrams per liter.</summary>
    [Required, MinLength(1), ValidateEnumeratedItems]
    public required List<WaterIonLevelRequest> Ions { get; init; }
}

/// <summary>An ion concentration in a water profile.</summary>
public sealed record WaterIonLevelRequest
{
    /// <summary>Ion name, such as chloride or sulfate.</summary>
    [Required, StringLength(100, MinimumLength = 1)]
    public required string IonName { get; init; }

    /// <summary>Concentration in milligrams per liter.</summary>
    [Range(typeof(decimal), "0", "100000")]
    public required decimal AmountMgPerL { get; init; }
}

/// <summary>A salt and its ion mass fractions.</summary>
public sealed record SaltProfileRequest
{
    /// <summary>Salt name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Mass fraction of each ion present in the salt.</summary>
    [Required, MinLength(1)]
    public required Dictionary<string, decimal> IonMassFractions { get; init; }
}
