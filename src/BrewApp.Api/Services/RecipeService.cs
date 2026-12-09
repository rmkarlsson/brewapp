using System.Data;
using System.Text.Json;
using BrewApp.Api.Contracts;
using BrewApp.Api.Data;
using BrewApp.Api.Data.Entities;
using BrewApp.Core.Recipes;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BrewApp.Api.Services;

internal sealed class RecipeService(BrewAppDbContext dbContext) : IRecipeService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<RecipeResponse>> GetAllAsync(
        string ownerId,
        CancellationToken cancellationToken)
    {
        var recipes = await dbContext.Recipes
            .AsNoTracking()
            .Include(recipe => recipe.Versions.OrderBy(version => version.VersionNumber))
            .Where(recipe => recipe.OwnerId == ownerId)
            .OrderBy(recipe => recipe.Name)
            .ToListAsync(cancellationToken);

        return recipes.Select(ToResponse).ToArray();
    }

    private async Task<SelectedProfiles?> LoadProfileSelectionAsync(
        Guid? systemProfileId,
        Guid? sourceWaterProfileId,
        Guid? targetWaterProfileId,
        Guid? mashProfileId,
        string ownerId,
        bool allowMissing,
        CancellationToken cancellationToken)
    {
        if (systemProfileId is null
            && sourceWaterProfileId is null
            && targetWaterProfileId is null
            && mashProfileId is null)
        {
            if (allowMissing)
            {
                return null;
            }

            throw new ArgumentException("System and water profiles must be selected.");
        }

        if (systemProfileId is null || sourceWaterProfileId is null || targetWaterProfileId is null || mashProfileId is null)
        {
            throw new ArgumentException("System, source water, target water and mash profiles must all be selected.");
        }

        var system = await dbContext.SystemProfiles.SingleOrDefaultAsync(
            profile => profile.Id == systemProfileId && profile.OwnerId == ownerId,
            cancellationToken);
        var sourceWater = await dbContext.WaterProfiles.SingleOrDefaultAsync(
            profile => profile.Id == sourceWaterProfileId && profile.OwnerId == ownerId,
            cancellationToken);
        var targetWater = await dbContext.WaterProfiles.SingleOrDefaultAsync(
            profile => profile.Id == targetWaterProfileId && profile.OwnerId == ownerId,
            cancellationToken);
        var mash = await dbContext.MashProfiles.SingleOrDefaultAsync(
            profile => profile.Id == mashProfileId && profile.OwnerId == ownerId,
            cancellationToken);

        if (system is null || sourceWater is null || targetWater is null || mash is null)
        {
            throw new ArgumentException("Selected profiles were not found for the current user.");
        }

        return new SelectedProfiles(system, sourceWater, targetWater, mash);
    }

    private static string SerializeProfileSnapshot(SelectedProfiles profiles) =>
        JsonSerializer.Serialize(
            new RecipeProfileSnapshotResponse(
                BrewingProfileMappings.ToSnapshot(profiles.System),
                BrewingProfileMappings.ToSnapshot(profiles.SourceWater),
                BrewingProfileMappings.ToSnapshot(profiles.TargetWater),
                BrewingProfileMappings.ToSnapshot(profiles.Mash)),
            JsonOptions);

    public async Task<RecipeResponse?> GetAsync(
        Guid recipeId,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var recipe = await dbContext.Recipes
            .AsNoTracking()
            .Include(item => item.Versions.OrderBy(version => version.VersionNumber))
            .SingleOrDefaultAsync(
                item => item.Id == recipeId && item.OwnerId == ownerId,
                cancellationToken);

        return recipe is null ? null : ToResponse(recipe);
    }

    public async Task<RecipeResponse> CreateAsync(
        RecipeDraftRequest draft,
        string ownerId,
        CancellationToken cancellationToken)
    {
        ValidateDraft(draft);
        await ValidateCatalogReferencesAsync(draft, cancellationToken);
        var profiles = await LoadProfileSelectionAsync(
            draft.SystemProfileId,
            draft.SourceWaterProfileId,
            draft.TargetWaterProfileId,
            draft.MashProfileId,
            ownerId,
            allowMissing: false,
            cancellationToken)
            ?? throw new InvalidOperationException("Validated profile selection was unexpectedly missing.");

        var now = DateTimeOffset.UtcNow;
        var recipe = new RecipeEntity
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Name = draft.Name,
            DraftJson = Serialize(draft),
            SystemProfileId = profiles.System.Id,
            SourceWaterProfileId = profiles.SourceWater.Id,
            TargetWaterProfileId = profiles.TargetWater.Id,
            MashProfileId = profiles.Mash.Id,
            CreatedAt = now,
            UpdatedAt = now,
            Revision = 1
        };

        dbContext.Recipes.Add(recipe);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(recipe);
    }

    public async Task<RecipeResponse?> SaveDraftAsync(
        Guid recipeId,
        RecipeDraftRequest draft,
        string ownerId,
        CancellationToken cancellationToken)
    {
        ValidateDraft(draft);

        var recipe = await dbContext.Recipes
            .Include(item => item.Versions.OrderBy(version => version.VersionNumber))
            .SingleOrDefaultAsync(
                item => item.Id == recipeId && item.OwnerId == ownerId,
                cancellationToken);

        if (recipe is null)
        {
            return null;
        }

        await ValidateCatalogReferencesAsync(draft, cancellationToken);
        var profiles = await LoadProfileSelectionAsync(
            draft.SystemProfileId,
            draft.SourceWaterProfileId,
            draft.TargetWaterProfileId,
            draft.MashProfileId,
            ownerId,
            allowMissing: false,
            cancellationToken)
            ?? throw new InvalidOperationException("Validated profile selection was unexpectedly missing.");

        recipe.Name = draft.Name;
        recipe.DraftJson = Serialize(draft);
        recipe.SystemProfileId = profiles.System.Id;
        recipe.SourceWaterProfileId = profiles.SourceWater.Id;
        recipe.TargetWaterProfileId = profiles.TargetWater.Id;
        recipe.MashProfileId = profiles.Mash.Id;
        recipe.UpdatedAt = DateTimeOffset.UtcNow;
        recipe.Revision++;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new RecipeConflictException(
                "The recipe changed while the draft was being saved. Reload it and try again.",
                exception);
        }

        return ToResponse(recipe);
    }

    public async Task<RecipeVersionResponse?> FreezeAsync(
        Guid recipeId,
        string ownerId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var recipe = await dbContext.Recipes
            .Include(item => item.Versions.OrderBy(version => version.VersionNumber))
            .SingleOrDefaultAsync(
                item => item.Id == recipeId && item.OwnerId == ownerId,
                cancellationToken);

        if (recipe is null)
        {
            return null;
        }

        if (recipe.DraftJson is null)
        {
            throw new RecipeConflictException("There is no editable draft to freeze.");
        }

        var draft = Deserialize(recipe.DraftJson);
        ValidateDraft(draft);
        await ValidateCatalogReferencesAsync(draft, cancellationToken);
        var profiles = await LoadProfileSelectionAsync(
            recipe.SystemProfileId,
            recipe.SourceWaterProfileId,
            recipe.TargetWaterProfileId,
            recipe.MashProfileId,
            ownerId,
            allowMissing: true,
            cancellationToken);
        var versionNumber = recipe.Versions.Count == 0
            ? 1
            : recipe.Versions.Max(version => version.VersionNumber) + 1;
        var frozenAt = DateTimeOffset.UtcNow;
        var version = new RecipeVersionEntity
        {
            Id = Guid.NewGuid(),
            RecipeId = recipe.Id,
            VersionNumber = versionNumber,
            SnapshotJson = recipe.DraftJson,
            CalculationProfileSnapshotJson = profiles is null
                ? null
                : SerializeProfileSnapshot(profiles),
            FrozenAt = frozenAt
        };

        recipe.Versions.Add(version);
        recipe.DraftJson = null;
        recipe.UpdatedAt = frozenAt;
        recipe.Revision++;
        dbContext.RecipeVersions.Add(version);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new RecipeConflictException(
                "The recipe changed while the version was being frozen. Reload it and try again.",
                exception);
        }
        catch (PostgresException exception) when (IsVersionNumberConflict(exception))
        {
            throw new RecipeConflictException(
                "The recipe version was created by another request. Reload it and try again.",
                exception);
        }
        catch (DbUpdateException exception) when (IsVersionNumberConflict(exception))
        {
            throw new RecipeConflictException(
                "The recipe version was created by another request. Reload it and try again.",
                exception);
        }

        return ToVersionResponse(version);
    }

    public async Task<RecipeVersionResponse?> GetVersionAsync(
        Guid recipeId,
        int versionNumber,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var version = await dbContext.RecipeVersions
            .AsNoTracking()
            .Include(item => item.Recipe)
            .SingleOrDefaultAsync(
                item => item.RecipeId == recipeId
                    && item.VersionNumber == versionNumber
                    && item.Recipe.OwnerId == ownerId,
                cancellationToken);

        return version is null ? null : ToVersionResponse(version);
    }

    private static RecipeResponse ToResponse(RecipeEntity recipe)
    {
        var draft = recipe.DraftJson is null
            ? null
            : ToResponse(Deserialize(recipe.DraftJson) with
            {
                SystemProfileId = recipe.SystemProfileId,
                SourceWaterProfileId = recipe.SourceWaterProfileId,
                TargetWaterProfileId = recipe.TargetWaterProfileId,
                MashProfileId = recipe.MashProfileId
            });

        return new RecipeResponse(
            recipe.Id,
            recipe.Name,
            recipe.CreatedAt,
            recipe.UpdatedAt,
            draft,
            recipe.Versions
                .OrderBy(version => version.VersionNumber)
                .Select(version => new RecipeVersionSummaryResponse(version.VersionNumber, version.FrozenAt))
                .ToArray());
    }

    private static RecipeVersionResponse ToVersionResponse(RecipeVersionEntity version) =>
        new(
            version.RecipeId,
            version.VersionNumber,
            version.FrozenAt,
            ToResponse(Deserialize(version.SnapshotJson)),
            version.CalculationProfileSnapshotJson is null
                ? null
                : JsonSerializer.Deserialize<RecipeProfileSnapshotResponse>(
                    version.CalculationProfileSnapshotJson,
                    JsonOptions)
                ?? throw new InvalidDataException("A stored profile snapshot could not be deserialized."));

    private static RecipeDraftResponse ToResponse(RecipeDraftRequest draft) =>
        new(
            draft.Name,
            draft.BatchSizeL,
            draft.BoilTimeMin,
            draft.TargetOgPlato,
            draft.TargetIbu,
            draft.SystemProfileId,
            draft.SourceWaterProfileId,
            draft.TargetWaterProfileId,
            draft.MashProfileId,
            draft.MashFermentables
                .Select(malt => new MaltShareResponse(malt.Name, malt.Percentage))
                .ToArray(),
            draft.BoilHops
                .Select(hop => new BoilHopShareResponse(hop.Name, hop.IbuPercentage, hop.BoilTimeMin))
                .ToArray(),
            draft.DryHops
                .Select(hop => new RecipeDryHopResponse(hop.Name, hop.GramsPerLiter, hop.ContactTimeDays))
                .ToArray(),
            draft.SaltSelections
                .Select(selection => new SaltSelectionResponse(selection.IonName, selection.SaltName))
                .ToArray());

    private static void ValidateDraft(RecipeDraftRequest draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        MaltShareValidator.Validate(
            draft.MashFermentables
                .Select(malt => new MaltShare(malt.Name, malt.Percentage))
                .ToArray());

        if (draft.BoilHops.Count > 0)
        {
            IbuShareValidator.Validate(
                draft.BoilHops
                    .Select(hop => new BoilHopShare(hop.Name, hop.IbuPercentage, hop.BoilTimeMin))
                    .ToArray());
        }
        else if (draft.TargetIbu > 0)
        {
            throw new ArgumentException(
                "Bittering hops are required when target IBU is greater than zero.",
                nameof(draft));
        }

        if (draft.BoilHops.Any(hop => hop.BoilTimeMin > draft.BoilTimeMin))
        {
            throw new ArgumentException(
                "A bittering hop boil time cannot exceed the recipe boil time.",
                nameof(draft));
        }
    }

    private async Task ValidateCatalogReferencesAsync(
        RecipeDraftRequest draft,
        CancellationToken cancellationToken)
    {
        var fermentableNames = draft.MashFermentables
            .Select(item => item.Name.Trim().ToUpperInvariant())
            .Distinct()
            .ToArray();
        var knownFermentableNames = await dbContext.Fermentables
            .Where(item => fermentableNames.Contains(item.NormalizedName))
            .Select(item => item.NormalizedName)
            .ToHashSetAsync(cancellationToken);
        var missingFermentable = draft.MashFermentables
            .FirstOrDefault(item => !knownFermentableNames.Contains(item.Name.Trim().ToUpperInvariant()));
        if (missingFermentable is not null)
        {
            throw new ArgumentException(
                $"Fermentable '{missingFermentable.Name}' was not found in the ingredient catalog.",
                nameof(draft));
        }

        var hops = draft.BoilHops.Select(item => item.Name)
            .Concat(draft.DryHops.Select(item => item.Name))
            .ToArray();
        var hopNames = hops.Select(name => name.Trim().ToUpperInvariant()).Distinct().ToArray();
        var knownHopNames = await dbContext.Hops
            .Where(item => hopNames.Contains(item.NormalizedName))
            .Select(item => item.NormalizedName)
            .ToHashSetAsync(cancellationToken);
        var missingHop = hops.FirstOrDefault(name => !knownHopNames.Contains(name.Trim().ToUpperInvariant()));
        if (missingHop is not null)
        {
            throw new ArgumentException(
                $"Hop '{missingHop}' was not found in the ingredient catalog.",
                nameof(draft));
        }
    }

    private static string Serialize(RecipeDraftRequest draft) =>
        JsonSerializer.Serialize(draft, JsonOptions);

    private static RecipeDraftRequest Deserialize(string json) =>
        JsonSerializer.Deserialize<RecipeDraftRequest>(json, JsonOptions)
        ?? throw new InvalidDataException("A stored recipe snapshot could not be deserialized.");

    private static bool IsVersionNumberConflict(DbUpdateException exception) =>
        exception.InnerException is PostgresException innerException
        && IsVersionNumberConflict(innerException);

    private static bool IsVersionNumberConflict(PostgresException exception) =>
        exception.SqlState is PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.SerializationFailure;

    private sealed record SelectedProfiles(
        SystemProfileEntity System,
        WaterProfileEntity SourceWater,
        WaterProfileEntity TargetWater,
        MashProfileEntity Mash);
}
