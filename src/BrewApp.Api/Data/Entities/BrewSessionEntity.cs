namespace BrewApp.Api.Data.Entities;

internal sealed class BrewSessionEntity
{
    public Guid Id { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public Guid RecipeId { get; set; }

    public Guid RecipeVersionId { get; set; }

    public DateTimeOffset BrewedAt { get; set; }

    public decimal InitialAcidAddedMl { get; set; }

    public string? BrewdayComment { get; set; }

    public decimal? PostMashVolumeL { get; set; }

    public decimal? PostMashOgPlato { get; set; }

    public decimal? PostBoilVolumeL { get; set; }

    public decimal? PostBoilOgPlato { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ApplicationUser Owner { get; set; } = null!;

    public RecipeEntity Recipe { get; set; } = null!;

    public RecipeVersionEntity RecipeVersion { get; set; } = null!;

    public List<PhMeasurementEntity> PhMeasurements { get; set; } = [];

    public TastingNoteEntity? TastingNote { get; set; }
}
