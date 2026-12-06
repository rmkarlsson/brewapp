using BrewApp.Api.Contracts;
using BrewApp.Core.Calculations;
using BrewApp.Core.Profiles;
using BrewApp.Core.Recipes;

namespace BrewApp.Api.Services;

internal sealed class RecipeCalculationService(IRecipeCalculator calculator) : IRecipeCalculationService
{
    public RecipeCalculationResponse Calculate(
        RecipeCalculationRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var recipe = new RecipeDraft(
            request.Recipe.Name,
            request.Recipe.BatchSizeL,
            request.Recipe.BoilTimeMin,
            request.Recipe.TargetOgPlato,
            request.Recipe.TargetIbu,
            request.Recipe.MashFermentables
                .Select(malt => new MaltShare(malt.Name, malt.Percentage))
                .ToArray(),
            request.Recipe.BoilHops
                .Select(hop => new BoilHopShare(hop.Name, hop.IbuPercentage, hop.BoilTimeMin))
                .ToArray(),
            request.Recipe.DryHops
                .Select(hop => new DryHopAddition(hop.Name, hop.GramsPerLiter, hop.ContactTimeDays))
                .ToArray(),
            request.Recipe.SaltSelections
                .Select(selection => new SaltSelection(selection.IonName, selection.SaltName))
                .ToArray());

        var context = new RecipeCalculationContext(
            new SystemProfile(
                request.Context.System.Name,
                request.Context.System.BoilOffLitersPerHour,
                request.Context.System.TrubLossLiters),
            request.Context.MashEfficiency,
            request.Context.MaltCatalog
                .Select(malt => new MaltCatalogEntry(malt.Name, malt.ExtractPotential))
                .ToArray(),
            request.Context.HopCatalog
                .Select(hop => new HopCatalogEntry(hop.Name, hop.AlphaAcidFraction))
                .ToArray(),
            ToWaterProfile(request.Context.SourceWater),
            ToWaterProfile(request.Context.TargetWater),
            request.Context.SaltCatalog
                .Select(salt => new SaltProfile(salt.Name, salt.IonMassFractions))
                .ToArray());

        var plan = calculator.Calculate(recipe, context);
        cancellationToken.ThrowIfCancellationRequested();

        return new RecipeCalculationResponse(
            new RecipeVolumesResponse(
                plan.Volumes.VolumeIntoFermenterL,
                plan.Volumes.PostBoilVolumeL,
                plan.Volumes.BoilOffL,
                plan.Volumes.PreBoilVolumeL,
                plan.Volumes.PreBoilOgPlato),
            new MaltBillResponse(
                plan.MashMaltBill.TotalAmountKg,
                plan.MashMaltBill.GrainAbsorptionLossL,
                plan.MashMaltBill.Items
                    .Select(item => new MaltAmountResponse(item.Name, item.Percentage, item.AmountKg))
                    .ToArray()),
            plan.BoilHops
                .Select(hop => new HopAdditionResponse(
                    hop.Name,
                    hop.IbuPercentage,
                    hop.BoilTimeMin,
                    hop.AmountG))
                .ToArray(),
            plan.DryHops
                .Select(hop => new DryHopAdditionResponse(
                    hop.Name,
                    hop.GramsPerLiter,
                    hop.ContactTimeDays,
                    hop.AmountG))
                .ToArray(),
            plan.Water.TotalWaterL,
            plan.SaltAdditions.Additions
                .Select(salt => new SaltAdditionResponse(salt.IonName, salt.SaltName, salt.AmountG))
                .ToArray());
    }

    private static WaterProfile ToWaterProfile(WaterProfileRequest request) =>
        new(
            request.Name,
            request.Ions
                .Select(ion => new WaterIonLevel(ion.IonName, ion.AmountMgPerL))
                .ToArray());
}
