namespace BrewApp.Core.Calculations;

public sealed record BrewPlan(
    RecipeVolumePlan Volumes,
    MaltBillPlan MashMaltBill);
