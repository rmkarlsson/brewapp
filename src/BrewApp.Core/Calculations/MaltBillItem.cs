namespace BrewApp.Core.Calculations;

public sealed record MaltBillItem(
    string Name,
    decimal Percentage,
    decimal AmountKg);
