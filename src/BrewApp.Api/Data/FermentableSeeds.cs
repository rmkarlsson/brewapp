using BrewApp.Api.Data.Entities;

namespace BrewApp.Api.Data;

internal static class FermentableSeeds
{
    internal static readonly FermentableEntity[] All =
    [
        Create("10000000-0000-0000-0000-000000000001", "Pale Ale Malt", 0.80m, 6),
        Create("10000000-0000-0000-0000-000000000002", "Best a-xl", 0.80m, 3),
        Create("10000000-0000-0000-0000-000000000003", "Caramunich 3", 0.73m, 150),
        Create("10000000-0000-0000-0000-000000000004", "Simpson T50", 0.70m, 130),
        Create("10000000-0000-0000-0000-000000000005", "Crisp 240", 0.71m, 240),
        Create("10000000-0000-0000-0000-000000000006", "Caramunich 2", 0.73m, 120),
        Create("10000000-0000-0000-0000-000000000007", "Carapils", 0.72m, 4),
        Create("10000000-0000-0000-0000-000000000008", "Munich I", 0.78m, 15),
        Create("10000000-0000-0000-0000-000000000009", "Munich II", 0.78m, 22),
        Create("10000000-0000-0000-0000-000000000010", "Carafa special 2", 0.72m, 1150),
        Create("10000000-0000-0000-0000-000000000011", "Brunmalt", 0.69m, 450),
        Create("10000000-0000-0000-0000-000000000012", "Brunmalt Crisp", 0.69m, 150),
        Create("10000000-0000-0000-0000-000000000013", "Amber malt", 0.74m, 80),
        Create("10000000-0000-0000-0000-000000000014", "Low color chocolate malt", 0.72m, 580),
        Create("10000000-0000-0000-0000-000000000015", "Wheat malt", 0.78m, 3),
        Create("10000000-0000-0000-0000-000000000016", "Unmalted wheat", 0.73m, 3),
        Create("10000000-0000-0000-0000-000000000017", "Socker", 1.0m, 0)
    ];

    private static FermentableEntity Create(
        string id,
        string name,
        decimal extractPercent,
        decimal colorEbc) =>
        new()
        {
            Id = Guid.Parse(id),
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            ExtractPercent = extractPercent,
            ColorEbc = colorEbc
        };
}
