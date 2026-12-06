using BrewApp.Api.Contracts;
using BrewApp.Api.Data;
using BrewApp.Core.Calculations;
using BrewApp.Core.Profiles;
using BrewApp.Core.Recipes;
using Microsoft.EntityFrameworkCore;

namespace BrewApp.Api.Services;

internal sealed class RecipeCalculationService(
    IRecipeCalculator calculator,
    BrewAppDbContext dbContext) : IRecipeCalculationService
{
    public async Task<RecipeCalculationResponse> CalculateAsync(
        RecipeCalculationRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var system = await dbContext.SystemProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                profile => profile.Id == request.Recipe.SystemProfileId && profile.OwnerId == ownerId,
                cancellationToken);
        var sourceWater = await dbContext.WaterProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                profile => profile.Id == request.Recipe.SourceWaterProfileId && profile.OwnerId == ownerId,
                cancellationToken);
        var targetWater = await dbContext.WaterProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                profile => profile.Id == request.Recipe.TargetWaterProfileId && profile.OwnerId == ownerId,
                cancellationToken);
        if (system is null || sourceWater is null || targetWater is null)
        {
            throw new ArgumentException("Selected profiles were not found for the current user.");
        }

        var maltCatalog = await dbContext.Fermentables
            .AsNoTracking()
            .Select(item => new MaltCatalogEntry(item.Name, item.ExtractPercent))
            .ToArrayAsync(cancellationToken);
        var hopCatalog = await dbContext.Hops
            .AsNoTracking()
            .Select(item => new HopCatalogEntry(item.Name, item.AlphaAcidFraction))
            .ToArrayAsync(cancellationToken);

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
            new SystemProfile(system.Name, system.BoilOffLitersPerHour, system.TrubLossLiters),
            system.MashEfficiency,
            maltCatalog,
            hopCatalog,
            BrewingProfileMappings.ToCore(sourceWater),
            BrewingProfileMappings.ToCore(targetWater));

        var plan = calculator.Calculate(recipe, context);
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

}
