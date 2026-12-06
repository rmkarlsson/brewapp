using BrewApp.Core.Profiles;
using BrewApp.Core.Recipes;

namespace BrewApp.Core.Calculations;

public sealed class WaterSaltCalculator : IWaterSaltCalculator
{
    private static readonly SaltProfile[] SupportedSalts =
    [
        new("Calcium chloride", new Dictionary<string, decimal>
        {
            ["Calcium"] = 0.278m,
            ["Chloride"] = 0.492m
        }),
        new("Calcium sulfate", new Dictionary<string, decimal>
        {
            ["Calcium"] = 0.276m,
            ["Sulfate"] = 0.662m
        })
    ];

    public SaltAdditionPlan Calculate(
        WaterProfile sourceWater,
        WaterProfile targetWater,
        IReadOnlyCollection<SaltSelection> saltSelections,
        decimal waterVolumeL)
    {
        ArgumentNullException.ThrowIfNull(sourceWater);
        ArgumentNullException.ThrowIfNull(targetWater);
        ArgumentNullException.ThrowIfNull(saltSelections);

        if (waterVolumeL <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(waterVolumeL));
        }

        var sourceIons = ToIonMap(sourceWater);
        var targetIons = ToIonMap(targetWater);
        var salts = ToSaltMap(SupportedSalts);
        var selections = ToSelectionMap(saltSelections);

        if (targetIons.Count == 0)
        {
            throw new ArgumentException("Target water profile must contain at least one ion.", nameof(targetWater));
        }

        if (selections.Count != targetIons.Count
            || targetIons.Keys.Any(ionName => !selections.ContainsKey(ionName)))
        {
            throw new ArgumentException(
                "Each target ion must have exactly one selected salt.",
                nameof(saltSelections));
        }

        var additions = targetIons.Select(target =>
        {
            if (!sourceIons.TryGetValue(target.Key, out var sourceAmount))
            {
                throw new ArgumentException(
                    $"Source water profile does not contain ion '{target.Key}'.",
                    nameof(sourceWater));
            }

            var selection = selections[target.Key];
            if (!salts.TryGetValue(selection.SaltName, out var salt))
            {
                throw new ArgumentException(
                    $"Salt '{selection.SaltName}' is not supported. Use calcium chloride or calcium sulfate.",
                    nameof(saltSelections));
            }

            if (!TryGetIonFraction(salt, target.Key, out var ionMassFraction))
            {
                throw new ArgumentException(
                    $"Salt '{salt.Name}' does not contain ion '{target.Key}'.",
                    nameof(saltSelections));
            }

            var deficitMgPerL = target.Value - sourceAmount;
            var amountG = deficitMgPerL <= 0
                ? 0
                : deficitMgPerL * waterVolumeL / 1000m / ionMassFraction;

            return new SaltAdditionItem(target.Key, salt.Name, amountG);
        }).ToArray();

        return new SaltAdditionPlan(additions);
    }

    private static Dictionary<string, decimal> ToIonMap(WaterProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.Name) || profile.Ions is null)
        {
            throw new ArgumentException("Water profile must have a name and ion data.", nameof(profile));
        }

        var ions = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var ion in profile.Ions)
        {
            if (ion is null || string.IsNullOrWhiteSpace(ion.IonName) || ion.AmountMgPerL < 0)
            {
                throw new ArgumentException("Water ion names must be provided and concentrations cannot be negative.", nameof(profile));
            }

            if (!ions.TryAdd(ion.IonName, ion.AmountMgPerL))
            {
                throw new ArgumentException($"Duplicate ion '{ion.IonName}' in water profile.", nameof(profile));
            }
        }

        return ions;
    }

    private static Dictionary<string, SaltProfile> ToSaltMap(IReadOnlyCollection<SaltProfile> saltCatalog)
    {
        var salts = new Dictionary<string, SaltProfile>(StringComparer.OrdinalIgnoreCase);
        foreach (var salt in saltCatalog)
        {
            if (salt is null
                || string.IsNullOrWhiteSpace(salt.Name)
                || salt.IonMassFractions is null
                || salt.IonMassFractions.Count == 0)
            {
                throw new ArgumentException("Each salt must have a name and ion composition.", nameof(saltCatalog));
            }

            if (salt.IonMassFractions.Any(ion => string.IsNullOrWhiteSpace(ion.Key) || ion.Value <= 0 || ion.Value > 1))
            {
                throw new ArgumentException(
                    $"Salt '{salt.Name}' has an invalid ion mass fraction.",
                    nameof(saltCatalog));
            }

            if (!salts.TryAdd(salt.Name, salt))
            {
                throw new ArgumentException($"Duplicate salt '{salt.Name}' in catalog.", nameof(saltCatalog));
            }
        }

        return salts;
    }

    private static Dictionary<string, SaltSelection> ToSelectionMap(
        IReadOnlyCollection<SaltSelection> selections)
    {
        var result = new Dictionary<string, SaltSelection>(StringComparer.OrdinalIgnoreCase);
        foreach (var selection in selections)
        {
            if (selection is null
                || string.IsNullOrWhiteSpace(selection.IonName)
                || string.IsNullOrWhiteSpace(selection.SaltName))
            {
                throw new ArgumentException("Each salt selection must specify an ion and a salt.", nameof(selections));
            }

            if (!result.TryAdd(selection.IonName, selection))
            {
                throw new ArgumentException($"Duplicate salt selection for ion '{selection.IonName}'.", nameof(selections));
            }
        }

        return result;
    }

    private static bool TryGetIonFraction(SaltProfile salt, string ionName, out decimal fraction)
    {
        foreach (var ion in salt.IonMassFractions)
        {
            if (string.Equals(ion.Key, ionName, StringComparison.OrdinalIgnoreCase))
            {
                fraction = ion.Value;
                return true;
            }
        }

        fraction = 0;
        return false;
    }
}
