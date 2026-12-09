namespace BrewApp.Api.Data.Entities;

internal sealed class RecipeVersionEntity
{
    public Guid Id { get; set; }

    public Guid RecipeId { get; set; }

    public int VersionNumber { get; set; }

    public string SnapshotJson { get; set; } = string.Empty;

    public string? CalculationProfileSnapshotJson { get; set; }

    public DateTimeOffset FrozenAt { get; set; }

    public RecipeEntity Recipe { get; set; } = null!;

    public List<BrewSessionEntity> BrewSessions { get; set; } = [];
}
