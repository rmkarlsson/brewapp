namespace BrewApp.Core.Calculations;

public sealed record MaltBillPlan(
    decimal TotalAmountKg,
    decimal GrainAbsorptionLossL,
    IReadOnlyList<MaltBillItem> Items);
