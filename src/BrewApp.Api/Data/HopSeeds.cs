using BrewApp.Api.Data.Entities;

namespace BrewApp.Api.Data;

internal static class HopSeeds
{
    internal static readonly HopEntity[] All =
    [
        Create("20000000-0000-0000-0000-000000000001", "Cascade", 0.065m),
        Create("20000000-0000-0000-0000-000000000002", "Centennial", 0.10m),
        Create("20000000-0000-0000-0000-000000000003", "East Kent golding", 0.04m),
        Create("20000000-0000-0000-0000-000000000004", "Saaz", 0.035m),
        Create(
            "20000000-0000-0000-0000-000000000005",
            "Mandarina bavaria, oxidized",
            0.02m,
            "Oxiderade humlekottar har kraftigt reducerat alfasyra-innehåll"),
        Create("20000000-0000-0000-0000-000000000006", "Magnum", 0.17m),
        Create("20000000-0000-0000-0000-000000000007", "Idaho 7", 0.12m),
        Create("20000000-0000-0000-0000-000000000008", "Simco", 0.132m),
        Create("20000000-0000-0000-0000-000000000009", "Styrian golding", 0.032m)
    ];

    private static HopEntity Create(
        string id,
        string name,
        decimal alphaAcidFraction,
        string? comment = null) =>
        new()
        {
            Id = Guid.Parse(id),
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            AlphaAcidFraction = alphaAcidFraction,
            Comment = comment
        };
}
