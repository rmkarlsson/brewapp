using BrewApp.Api.Contracts;
using BrewApp.Api.Data;
using BrewApp.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BrewApp.Api.Services;

internal sealed class BrewSessionService(BrewAppDbContext dbContext) : IBrewSessionService
{
    public async Task<IReadOnlyList<BrewSessionResponse>> GetAllAsync(
        string ownerId,
        CancellationToken cancellationToken)
    {
        var sessions = await dbContext.BrewSessions
            .AsNoTracking()
            .Include(session => session.PhMeasurements)
            .Include(session => session.RecipeVersion)
            .Where(session => session.OwnerId == ownerId)
            .OrderByDescending(session => session.BrewedAt)
            .ToListAsync(cancellationToken);

        return sessions.Select(ToResponse).ToArray();
    }

    public async Task<BrewSessionResponse?> GetAsync(
        Guid id,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var session = await dbContext.BrewSessions
            .AsNoTracking()
            .Include(item => item.PhMeasurements)
            .Include(item => item.RecipeVersion)
            .SingleOrDefaultAsync(
                item => item.Id == id && item.OwnerId == ownerId,
                cancellationToken);

        return session is null ? null : ToResponse(session);
    }

    public async Task<BrewSessionResponse> CreateAsync(
        CreateBrewSessionRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        Validate(request.PhMeasurements);

        var version = await dbContext.RecipeVersions
            .Include(item => item.Recipe)
            .SingleOrDefaultAsync(
                item => item.RecipeId == request.RecipeId
                    && item.VersionNumber == request.RecipeVersionNumber
                    && item.Recipe.OwnerId == ownerId,
                cancellationToken)
            ?? throw new ArgumentException("The frozen recipe version was not found for the current user.");

        var now = DateTimeOffset.UtcNow;
        var session = new BrewSessionEntity
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            RecipeId = request.RecipeId,
            RecipeVersionId = version.Id,
            BrewedAt = request.BrewedAt,
            InitialAcidAddedMl = request.InitialAcidAddedMl,
            BrewdayComment = NormalizeComment(request.BrewdayComment),
            PostMashVolumeL = request.PostMash?.VolumeL,
            PostMashOgPlato = request.PostMash?.OgPlato,
            PostBoilVolumeL = request.PostBoil?.VolumeL,
            PostBoilOgPlato = request.PostBoil?.OgPlato,
            CreatedAt = now,
            UpdatedAt = now
        };

        session.PhMeasurements = request.PhMeasurements
            .Select((measurement, sequence) => new PhMeasurementEntity
            {
                Id = Guid.NewGuid(),
                BrewSessionId = session.Id,
                Sequence = sequence,
                Ph = measurement.Ph,
                Phase = measurement.Phase,
                MinutesIntoPhase = measurement.MinutesIntoPhase,
                AcidAddedMl = measurement.AcidAddedMl
            })
            .ToList();

        dbContext.BrewSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(session);
    }

    public async Task<BrewSessionResponse?> UpdateAsync(
        Guid id,
        UpdateBrewSessionRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        Validate(request.PhMeasurements);

        var session = await dbContext.BrewSessions
            .Include(item => item.PhMeasurements)
            .Include(item => item.RecipeVersion)
            .SingleOrDefaultAsync(
                item => item.Id == id && item.OwnerId == ownerId,
                cancellationToken);
        if (session is null)
        {
            return null;
        }

        session.BrewedAt = request.BrewedAt;
        session.InitialAcidAddedMl = request.InitialAcidAddedMl;
        session.BrewdayComment = NormalizeComment(request.BrewdayComment);
        session.PostMashVolumeL = request.PostMash?.VolumeL;
        session.PostMashOgPlato = request.PostMash?.OgPlato;
        session.PostBoilVolumeL = request.PostBoil?.VolumeL;
        session.PostBoilOgPlato = request.PostBoil?.OgPlato;
        session.UpdatedAt = DateTimeOffset.UtcNow;

        var existingMeasurements = session.PhMeasurements
            .OrderBy(measurement => measurement.Sequence)
            .ToArray();
        for (var sequence = 0; sequence < request.PhMeasurements.Count; sequence++)
        {
            var measurement = request.PhMeasurements[sequence];
            if (sequence < existingMeasurements.Length)
            {
                existingMeasurements[sequence].Ph = measurement.Ph;
                existingMeasurements[sequence].Phase = measurement.Phase;
                existingMeasurements[sequence].MinutesIntoPhase = measurement.MinutesIntoPhase;
                existingMeasurements[sequence].AcidAddedMl = measurement.AcidAddedMl;
                continue;
            }

            session.PhMeasurements.Add(new PhMeasurementEntity
            {
                Id = Guid.NewGuid(),
                BrewSessionId = session.Id,
                Sequence = sequence,
                Ph = measurement.Ph,
                Phase = measurement.Phase,
                MinutesIntoPhase = measurement.MinutesIntoPhase,
                AcidAddedMl = measurement.AcidAddedMl
            });
        }

        foreach (var measurement in existingMeasurements.Skip(request.PhMeasurements.Count))
        {
            session.PhMeasurements.Remove(measurement);
            dbContext.PhMeasurements.Remove(measurement);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(session);
    }

    private static void Validate(IReadOnlyCollection<PhMeasurementRequest> measurements)
    {
        if (measurements.Any(measurement => measurement.Ph < 0 || measurement.Ph > 14))
        {
            throw new ArgumentException("pH must be between 0 and 14.");
        }

        if (measurements.Any(measurement =>
                measurement.MinutesIntoPhase < 0
                || measurement.AcidAddedMl < 0))
        {
            throw new ArgumentException("Phase time and acid amount must not be negative.");
        }

        if (measurements.Any(measurement => measurement.Phase is not ("mash" or "boil")))
        {
            throw new ArgumentException("pH measurement phase must be 'mash' or 'boil'.");
        }
    }

    private static BrewSessionResponse ToResponse(BrewSessionEntity session)
    {
        var measurements = session.PhMeasurements
            .OrderBy(measurement => measurement.Sequence)
            .Select(measurement => new PhMeasurementResponse(
                measurement.Ph,
                measurement.Phase,
                measurement.MinutesIntoPhase,
                measurement.AcidAddedMl))
            .ToArray();

        return new BrewSessionResponse(
            session.Id,
            session.RecipeId,
            session.RecipeVersion.VersionNumber,
            session.BrewedAt,
            measurements,
            session.InitialAcidAddedMl,
            session.InitialAcidAddedMl
                + measurements.Sum(measurement => measurement.AcidAddedMl ?? 0m),
            session.BrewdayComment,
            session.PostMashVolumeL.HasValue && session.PostMashOgPlato.HasValue
                ? new PostMashMeasurementResponse(
                    session.PostMashVolumeL.Value,
                    session.PostMashOgPlato.Value)
                : null,
            session.PostBoilVolumeL.HasValue && session.PostBoilOgPlato.HasValue
                ? new PostBoilMeasurementResponse(
                    session.PostBoilVolumeL.Value,
                    session.PostBoilOgPlato.Value)
                : null,
            session.CreatedAt,
            session.UpdatedAt);
    }

    private static string? NormalizeComment(string? comment) =>
        string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
}
