namespace BrewApp.Core.Recipes;

public sealed record DryHopAddition(
    string Name,
    decimal GramsPerLiter,
    decimal ContactTimeDays);
