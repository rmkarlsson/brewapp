namespace BrewApp.Api.Data.Entities;

internal sealed class SystemProfileEntity
{
    public Guid Id { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string NormalizedName { get; set; } = string.Empty;

    public decimal MinMashVolumeL { get; set; }

    public decimal MaxGrainPerMashKg { get; set; }

    public decimal BoilOffLitersPerHour { get; set; }

    public decimal TrubLossLiters { get; set; }

    public decimal MashEfficiency { get; set; }

    public decimal BoilerDiameterMm { get; set; }

    public decimal SystemWeightKg { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ApplicationUser Owner { get; set; } = null!;
}
