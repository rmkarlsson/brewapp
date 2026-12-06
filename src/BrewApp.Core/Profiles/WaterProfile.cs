namespace BrewApp.Core.Profiles;

public sealed record WaterProfile(
    string Name,
    IReadOnlyCollection<WaterIonLevel> Ions);
