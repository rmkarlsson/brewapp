namespace BrewApp.Core.Calculations;

public sealed record DryHopPlanItem(
    string Name,
    decimal GramsPerLiter,
    decimal ContactTimeDays,
    decimal AmountG);
