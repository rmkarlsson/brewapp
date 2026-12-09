namespace BrewApp.Api.Data.Entities;

internal sealed class PhMeasurementEntity
{
    public Guid Id { get; set; }

    public Guid BrewSessionId { get; set; }

    public int Sequence { get; set; }

    public decimal Ph { get; set; }

    public string Phase { get; set; } = string.Empty;

    public decimal MinutesIntoPhase { get; set; }

    public decimal? AcidAddedMl { get; set; }

    public BrewSessionEntity BrewSession { get; set; } = null!;
}
