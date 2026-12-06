namespace BrewApp.Core.Profiles;

public sealed record SaltProfile(
    string Name,
    IReadOnlyDictionary<string, decimal> IonMassFractions);
