namespace BrewApp.Core.Profiles;

public sealed record SystemProfile(
    string Name,
    decimal BoilOffLitersPerHour,
    decimal TrubLossLiters);
