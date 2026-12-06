namespace BrewApp.Core.Recipes;

public sealed record RecipeDraft(
    string Name,
    decimal BatchSizeL,
    decimal BoilTimeMin,
    decimal TargetOgPlato,
    decimal TargetIbu,
    IReadOnlyList<MaltShare> MashFermentables,
    IReadOnlyList<BoilHopShare> BoilHops,
    IReadOnlyList<DryHopAddition> DryHops,
    IReadOnlyList<SaltSelection> SaltSelections);
