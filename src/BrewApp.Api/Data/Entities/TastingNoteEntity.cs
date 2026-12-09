namespace BrewApp.Api.Data.Entities;

internal sealed class TastingNoteEntity
{
    public Guid Id { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public Guid BrewSessionId { get; set; }

    public decimal? FinalGravityPlato { get; set; }

    public decimal? Ph { get; set; }

    public string? Aroma { get; set; }

    public string? Flavour { get; set; }

    public string? ColourAndAppearance { get; set; }

    public string? NextRecipeChanges { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ApplicationUser Owner { get; set; } = null!;

    public BrewSessionEntity BrewSession { get; set; } = null!;
}
