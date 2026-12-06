namespace BrewApp.Api.Data.Entities;

internal sealed class RecipeEntity
{
    public Guid Id { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? DraftJson { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int Revision { get; set; }

    public ApplicationUser Owner { get; set; } = null!;

    public List<RecipeVersionEntity> Versions { get; set; } = [];
}
