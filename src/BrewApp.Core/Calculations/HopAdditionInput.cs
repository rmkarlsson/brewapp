namespace BrewApp.Core.Calculations;

public sealed record HopAdditionInput(
    string Name,
    decimal IbuPercentage,
    decimal BoilTimeMin,
    decimal AlphaAcidFraction);
