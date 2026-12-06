namespace BrewApp.Api.Data.Entities;

internal sealed class FermentableEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string NormalizedName { get; set; } = string.Empty;

    public decimal ExtractPercent { get; set; }

    public decimal ColorEbc { get; set; }
}
