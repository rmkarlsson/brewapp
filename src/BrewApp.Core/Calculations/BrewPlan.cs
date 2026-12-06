namespace BrewApp.Core.Calculations;

public sealed record BrewPlan(
    RecipeVolumePlan Volumes,
    MaltBillPlan MashMaltBill,
    IReadOnlyList<HopAdditionPlan> BoilHops,
    IReadOnlyList<DryHopPlanItem> DryHops,
    WaterVolumePlan Water,
    SaltAdditionPlan SaltAdditions);
