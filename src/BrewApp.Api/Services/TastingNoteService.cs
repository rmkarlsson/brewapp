using BrewApp.Api.Contracts;
using BrewApp.Api.Data;
using BrewApp.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BrewApp.Api.Services;

internal sealed class TastingNoteService(BrewAppDbContext dbContext) : ITastingNoteService
{
    public async Task<TastingNoteResponse?> GetAsync(
        Guid brewSessionId,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var note = await dbContext.TastingNotes
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.BrewSessionId == brewSessionId
                    && item.OwnerId == ownerId,
                cancellationToken);

        return note is null ? null : ToResponse(note);
    }

    public async Task<TastingNoteResponse> CreateAsync(
        Guid brewSessionId,
        CreateTastingNoteRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        Validate(request);

        var session = await dbContext.BrewSessions
            .Include(item => item.TastingNote)
            .SingleOrDefaultAsync(
                item => item.Id == brewSessionId && item.OwnerId == ownerId,
                cancellationToken)
            ?? throw new ArgumentException("The brew session was not found for the current user.");

        if (session.TastingNote is not null)
        {
            throw new TastingConflictException("This brew session already has a tasting note.");
        }

        var now = DateTimeOffset.UtcNow;
        var note = new TastingNoteEntity
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            BrewSessionId = session.Id,
            FinalGravityPlato = request.FinalGravityPlato,
            Ph = request.Ph,
            Aroma = request.Aroma,
            Flavour = request.Flavour,
            ColourAndAppearance = request.ColourAndAppearance,
            NextRecipeChanges = request.NextRecipeChanges,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.TastingNotes.Add(note);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(note);
    }

    public async Task<TastingNoteResponse?> UpdateAsync(
        Guid brewSessionId,
        CreateTastingNoteRequest request,
        string ownerId,
        CancellationToken cancellationToken)
    {
        Validate(request);

        var note = await dbContext.TastingNotes
            .SingleOrDefaultAsync(
                item => item.BrewSessionId == brewSessionId
                    && item.OwnerId == ownerId,
                cancellationToken);
        if (note is null)
        {
            return null;
        }

        note.FinalGravityPlato = request.FinalGravityPlato;
        note.Ph = request.Ph;
        note.Aroma = request.Aroma;
        note.Flavour = request.Flavour;
        note.ColourAndAppearance = request.ColourAndAppearance;
        note.NextRecipeChanges = request.NextRecipeChanges;
        note.UpdatedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(note);
    }

    private static void Validate(CreateTastingNoteRequest request)
    {
        if (request.FinalGravityPlato is < 0.001m or > 99.999m)
        {
            throw new ArgumentException("Final gravity must be in degrees Plato.");
        }

        if (request.Ph is < 0m or > 14m)
        {
            throw new ArgumentException("pH must be between 0 and 14.");
        }
    }

    private static TastingNoteResponse ToResponse(TastingNoteEntity note) =>
        new(
            note.Id,
            note.BrewSessionId,
            note.FinalGravityPlato,
            note.Ph,
            note.Aroma,
            note.Flavour,
            note.ColourAndAppearance,
            note.NextRecipeChanges,
            note.CreatedAt,
            note.UpdatedAt);
}
