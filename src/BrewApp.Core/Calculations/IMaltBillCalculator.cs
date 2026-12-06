namespace BrewApp.Core.Calculations;

public interface IMaltBillCalculator
{
    MaltBillPlan Calculate(
        decimal preBoilOgPlato,
        decimal preBoilVolumeL,
        decimal mashEfficiency,
        IReadOnlyCollection<MaltBillInput> malts);
}
