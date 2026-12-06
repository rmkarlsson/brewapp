namespace BrewApp.Core.Calculations;

public sealed record RecipeVolumePlan(
    decimal VolumeIntoFermenterL,
    decimal PostBoilVolumeL,
    decimal BoilOffL,
    decimal PreBoilVolumeL,
    decimal PreBoilOgPlato);
