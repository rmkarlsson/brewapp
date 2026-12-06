namespace BrewApp.Core.Calculations;

public sealed record MaltBillInput(
    string Name,
    decimal Percentage,
    decimal ExtractPotential);
