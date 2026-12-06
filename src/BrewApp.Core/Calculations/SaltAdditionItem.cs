namespace BrewApp.Core.Calculations;

public sealed record SaltAdditionItem(
    string IonName,
    string SaltName,
    decimal AmountG);
