namespace BrewApp.Api.Data.Entities;

internal sealed class HopEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string NormalizedName { get; set; } = string.Empty;

    public decimal AlphaAcidFraction { get; set; }

    public string? Comment { get; set; }
}
