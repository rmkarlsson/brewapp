namespace BrewApp.Core.Calculations;

public sealed record MaltBillPlan(
    decimal TotalAmountKg,
    IReadOnlyList<MaltBillItem> Items);
