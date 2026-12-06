using BrewApp.Api.Contracts;
using BrewApp.Api.Data;
using BrewApp.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BrewApp.Api.Services;

internal sealed class IngredientCatalogService(BrewAppDbContext dbContext) : IIngredientCatalogService
{
    public async Task<IReadOnlyList<FermentableResponse>> GetFermentablesAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Fermentables
            .AsNoTracking()
            .OrderBy(item => item.Name)
            .Select(item => new FermentableResponse(
                item.Id,
                item.Name,
                item.ExtractPercent,
                item.ColorEbc))
            .ToArrayAsync(cancellationToken);

    public async Task<FermentableResponse?> GetFermentableAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var item = await dbContext.Fermentables
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        return item is null ? null : ToResponse(item);
    }

    public async Task<FermentableResponse> AddFermentableAsync(
        CreateFermentableRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (name.Length == 0)
        {
            throw new ArgumentException("Fermentable name cannot be blank.", nameof(request));
        }

        var normalizedName = name.ToUpperInvariant();
        if (await dbContext.Fermentables.AnyAsync(
                item => item.NormalizedName == normalizedName,
                cancellationToken))
        {
            throw new CatalogConflictException($"Fermentable '{name}' already exists.");
        }

        var item = new FermentableEntity
        {
            Id = Guid.NewGuid(),
            Name = name,
            NormalizedName = normalizedName,
            ExtractPercent = request.ExtractPercent,
            ColorEbc = request.ColorEbc
        };
        dbContext.Fermentables.Add(item);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new CatalogConflictException($"Fermentable '{name}' already exists.", exception);
        }

        return ToResponse(item);
    }

    public async Task<IReadOnlyList<HopResponse>> GetHopsAsync(CancellationToken cancellationToken) =>
        await dbContext.Hops
            .AsNoTracking()
            .OrderBy(item => item.Name)
            .Select(item => new HopResponse(
                item.Id,
                item.Name,
                item.AlphaAcidFraction,
                item.Comment))
            .ToArrayAsync(cancellationToken);

    public async Task<HopResponse?> GetHopAsync(Guid id, CancellationToken cancellationToken)
    {
        var item = await dbContext.Hops
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        return item is null ? null : ToResponse(item);
    }

    public async Task<HopResponse> AddHopAsync(
        CreateHopRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (name.Length == 0)
        {
            throw new ArgumentException("Hop name cannot be blank.", nameof(request));
        }

        var normalizedName = name.ToUpperInvariant();
        if (await dbContext.Hops.AnyAsync(
                item => item.NormalizedName == normalizedName,
                cancellationToken))
        {
            throw new CatalogConflictException($"Hop '{name}' already exists.");
        }

        var item = new HopEntity
        {
            Id = Guid.NewGuid(),
            Name = name,
            NormalizedName = normalizedName,
            AlphaAcidFraction = request.AlphaAcidFraction,
            Comment = request.Comment?.Trim()
        };
        dbContext.Hops.Add(item);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new CatalogConflictException($"Hop '{name}' already exists.", exception);
        }

        return ToResponse(item);
    }

    private static FermentableResponse ToResponse(FermentableEntity item) =>
        new(item.Id, item.Name, item.ExtractPercent, item.ColorEbc);

    private static HopResponse ToResponse(HopEntity item) =>
        new(item.Id, item.Name, item.AlphaAcidFraction, item.Comment);

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        };
}
