namespace BrewApp.Api.Data.Entities;

internal sealed class RecipeEntity
{
    public Guid Id { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? DraftJson { get; set; }

    public Guid? SystemProfileId { get; set; }

    public Guid? SourceWaterProfileId { get; set; }

    public Guid? TargetWaterProfileId { get; set; }

    public Guid? MashProfileId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int Revision { get; set; }

    public ApplicationUser Owner { get; set; } = null!;

    public SystemProfileEntity? SystemProfile { get; set; }

    public WaterProfileEntity? SourceWaterProfile { get; set; }

    public WaterProfileEntity? TargetWaterProfile { get; set; }

    public MashProfileEntity? MashProfile { get; set; }

    public List<RecipeVersionEntity> Versions { get; set; } = [];
}
