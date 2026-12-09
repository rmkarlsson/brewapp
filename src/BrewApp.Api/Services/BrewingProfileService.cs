using BrewApp.Api.Contracts;
using BrewApp.Api.Data;
using BrewApp.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BrewApp.Api.Services;

internal sealed class BrewingProfileService(BrewAppDbContext dbContext) : IBrewingProfileService
{
    public async Task<IReadOnlyList<SystemProfileResponse>> GetSystemProfilesAsync(
        string ownerId,
        CancellationToken cancellationToken) =>
        await dbContext.SystemProfiles
            .AsNoTracking()
            .Where(profile => profile.OwnerId == ownerId)
            .OrderBy(profile => profile.Name)
            .Select(profile => new SystemProfileResponse(
                profile.Id,
                profile.Name,
                profile.MinMashVolumeL,
                profile.MaxGrainPerMashKg,
                profile.BoilOffLitersPerHour,
                profile.TrubLossLiters,
                profile.MashEfficiency,
                profile.BoilerDiameterMm,
                profile.SystemWeightKg,
                profile.CreatedAt,
                profile.UpdatedAt))
            .ToArrayAsync(cancellationToken);

    public async Task<SystemProfileResponse?> GetSystemProfileAsync(
        Guid id,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var profile = await dbContext.SystemProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == id && item.OwnerId == ownerId,
                cancellationToken);

        return profile is null ? null : BrewingProfileMappings.ToResponse(profile);
    }

    public async Task<SystemProfileResponse> CreateSystemProfileAsync(
        CreateSystemProfileRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var name = NormalizeName(request.Name);
        var normalizedName = name.ToUpperInvariant();
        await EnsureUniqueSystemNameAsync(normalizedName, ownerId, null, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var profile = new SystemProfileEntity
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Name = name,
            NormalizedName = normalizedName,
            MinMashVolumeL = request.MinMashVolumeL,
            MaxGrainPerMashKg = request.MaxGrainPerMashKg,
            BoilOffLitersPerHour = request.BoilOffLitersPerHour,
            TrubLossLiters = request.TrubLossLiters,
            MashEfficiency = request.MashEfficiency,
            BoilerDiameterMm = request.BoilerDiameterMm,
            SystemWeightKg = request.SystemWeightKg,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.SystemProfiles.Add(profile);
        await SaveProfileAsync(
            () => $"System profile '{name}' already exists.",
            cancellationToken);

        return BrewingProfileMappings.ToResponse(profile);
    }

    public async Task<SystemProfileResponse?> UpdateSystemProfileAsync(
        Guid id,
        UpdateSystemProfileRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var profile = await dbContext.SystemProfiles.SingleOrDefaultAsync(
            item => item.Id == id && item.OwnerId == ownerId,
            cancellationToken);
        if (profile is null)
        {
            return null;
        }

        var name = NormalizeName(request.Name);
        var normalizedName = name.ToUpperInvariant();
        await EnsureUniqueSystemNameAsync(normalizedName, ownerId, id, cancellationToken);

        profile.Name = name;
        profile.NormalizedName = normalizedName;
        profile.MinMashVolumeL = request.MinMashVolumeL;
        profile.MaxGrainPerMashKg = request.MaxGrainPerMashKg;
        profile.BoilOffLitersPerHour = request.BoilOffLitersPerHour;
        profile.TrubLossLiters = request.TrubLossLiters;
        profile.MashEfficiency = request.MashEfficiency;
        profile.BoilerDiameterMm = request.BoilerDiameterMm;
        profile.SystemWeightKg = request.SystemWeightKg;
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        await SaveProfileAsync(
            () => $"System profile '{name}' already exists.",
            cancellationToken);

        return BrewingProfileMappings.ToResponse(profile);
    }

    public async Task<IReadOnlyList<WaterProfileResponse>> GetWaterProfilesAsync(
        string ownerId,
        CancellationToken cancellationToken)
    {
        var profiles = await dbContext.WaterProfiles
            .AsNoTracking()
            .Where(profile => profile.OwnerId == ownerId)
            .OrderBy(profile => profile.Name)
            .ToListAsync(cancellationToken);

        return profiles.Select(BrewingProfileMappings.ToResponse).ToArray();
    }

    public async Task<WaterProfileResponse?> GetWaterProfileAsync(
        Guid id,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var profile = await dbContext.WaterProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == id && item.OwnerId == ownerId,
                cancellationToken);

        return profile is null ? null : BrewingProfileMappings.ToResponse(profile);
    }

    public async Task<WaterProfileResponse> CreateWaterProfileAsync(
        CreateWaterProfileRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        ValidateIons(request.Ions);
        var name = NormalizeName(request.Name);
        var normalizedName = name.ToUpperInvariant();
        await EnsureUniqueWaterNameAsync(normalizedName, ownerId, null, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var profile = new WaterProfileEntity
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Name = name,
            NormalizedName = normalizedName,
            IonsJson = BrewingProfileMappings.SerializeIons(request.Ions),
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.WaterProfiles.Add(profile);
        await SaveProfileAsync(
            () => $"Water profile '{name}' already exists.",
            cancellationToken);

        return BrewingProfileMappings.ToResponse(profile);
    }

    public async Task<WaterProfileResponse?> UpdateWaterProfileAsync(
        Guid id,
        UpdateWaterProfileRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        ValidateIons(request.Ions);
        var profile = await dbContext.WaterProfiles.SingleOrDefaultAsync(
            item => item.Id == id && item.OwnerId == ownerId,
            cancellationToken);
        if (profile is null)
        {
            return null;
        }

        var name = NormalizeName(request.Name);
        var normalizedName = name.ToUpperInvariant();
        await EnsureUniqueWaterNameAsync(normalizedName, ownerId, id, cancellationToken);

        profile.Name = name;
        profile.NormalizedName = normalizedName;
        profile.IonsJson = BrewingProfileMappings.SerializeIons(request.Ions);
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        await SaveProfileAsync(
            () => $"Water profile '{name}' already exists.",
            cancellationToken);

        return BrewingProfileMappings.ToResponse(profile);
    }

    public async Task<IReadOnlyList<MashProfileResponse>> GetMashProfilesAsync(
        string ownerId,
        CancellationToken cancellationToken)
    {
        var profiles = await dbContext.MashProfiles
            .AsNoTracking()
            .Where(profile => profile.OwnerId == ownerId)
            .OrderBy(profile => profile.Name)
            .ToListAsync(cancellationToken);

        return profiles.Select(BrewingProfileMappings.ToResponse).ToArray();
    }

    public async Task<MashProfileResponse?> GetMashProfileAsync(
        Guid id,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var profile = await dbContext.MashProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == id && item.OwnerId == ownerId,
                cancellationToken);

        return profile is null ? null : BrewingProfileMappings.ToResponse(profile);
    }

    public async Task<MashProfileResponse> CreateMashProfileAsync(
        CreateMashProfileRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        ValidateMashSteps(request.Steps);
        var name = NormalizeName(request.Name);
        var normalizedName = name.ToUpperInvariant();
        await EnsureUniqueMashNameAsync(normalizedName, ownerId, null, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var profile = new MashProfileEntity
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Name = name,
            NormalizedName = normalizedName,
            StepsJson = BrewingProfileMappings.SerializeSteps(request.Steps),
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.MashProfiles.Add(profile);
        await SaveProfileAsync(
            () => $"Mash profile '{name}' already exists.",
            cancellationToken);

        return BrewingProfileMappings.ToResponse(profile);
    }

    public async Task<MashProfileResponse?> UpdateMashProfileAsync(
        Guid id,
        UpdateMashProfileRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        ValidateMashSteps(request.Steps);
        var profile = await dbContext.MashProfiles.SingleOrDefaultAsync(
            item => item.Id == id && item.OwnerId == ownerId,
            cancellationToken);
        if (profile is null)
        {
            return null;
        }

        var name = NormalizeName(request.Name);
        var normalizedName = name.ToUpperInvariant();
        await EnsureUniqueMashNameAsync(normalizedName, ownerId, id, cancellationToken);

        profile.Name = name;
        profile.NormalizedName = normalizedName;
        profile.StepsJson = BrewingProfileMappings.SerializeSteps(request.Steps);
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        await SaveProfileAsync(
            () => $"Mash profile '{name}' already exists.",
            cancellationToken);

        return BrewingProfileMappings.ToResponse(profile);
    }

    private async Task EnsureUniqueMashNameAsync(
        string normalizedName,
        string ownerId,
        Guid? exceptId,
        CancellationToken cancellationToken)
    {
        if (await dbContext.MashProfiles.AnyAsync(
                profile => profile.OwnerId == ownerId
                    && profile.NormalizedName == normalizedName
                    && profile.Id != exceptId,
                cancellationToken))
        {
            throw new ProfileConflictException("A mash profile with that name already exists.");
        }
    }

    private async Task EnsureUniqueSystemNameAsync(
        string normalizedName,
        string ownerId,
        Guid? exceptId,
        CancellationToken cancellationToken)
    {
        if (await dbContext.SystemProfiles.AnyAsync(
                profile => profile.OwnerId == ownerId
                    && profile.NormalizedName == normalizedName
                    && profile.Id != exceptId,
                cancellationToken))
        {
            throw new ProfileConflictException("A system profile with that name already exists.");
        }
    }

    private async Task EnsureUniqueWaterNameAsync(
        string normalizedName,
        string ownerId,
        Guid? exceptId,
        CancellationToken cancellationToken)
    {
        if (await dbContext.WaterProfiles.AnyAsync(
                profile => profile.OwnerId == ownerId
                    && profile.NormalizedName == normalizedName
                    && profile.Id != exceptId,
                cancellationToken))
        {
            throw new ProfileConflictException("A water profile with that name already exists.");
        }
    }

    private async Task SaveProfileAsync(
        Func<string> conflictMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new ProfileConflictException(conflictMessage());
        }
    }

    private static string NormalizeName(string name)
    {
        var normalized = name.Trim();
        if (normalized.Length == 0)
        {
            throw new ArgumentException("Profile name cannot be blank.", nameof(name));
        }

        return normalized;
    }

    private static void ValidateIons(IReadOnlyCollection<WaterIonLevelRequest> ions)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var ion in ions)
        {
            if (string.IsNullOrWhiteSpace(ion.IonName))
            {
                throw new ArgumentException("Water ion names cannot be blank.", nameof(ions));
            }

            if (!names.Add(ion.IonName.Trim()))
            {
                throw new ArgumentException(
                    $"Water ion '{ion.IonName}' is duplicated.",
                    nameof(ions));
            }
        }
    }

    private static void ValidateMashSteps(IReadOnlyCollection<MashStepRequest> steps)
    {
        if (steps.Count == 0)
        {
            throw new ArgumentException("A mash profile must contain at least one step.", nameof(steps));
        }

        if (steps.Any(step => step.TemperatureC < 0 || step.TemperatureC > 100))
        {
            throw new ArgumentException("Mash temperatures must be between 0 and 100 degrees Celsius.", nameof(steps));
        }

        if (steps.Any(step => step.DurationMin <= 0))
        {
            throw new ArgumentException("Mash step durations must be greater than zero.", nameof(steps));
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        };
}
