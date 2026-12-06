namespace BrewApp.Core.Calculations;

public sealed record HopAdditionPlan(
    string Name,
    decimal IbuPercentage,
    decimal BoilTimeMin,
    decimal AmountG);
