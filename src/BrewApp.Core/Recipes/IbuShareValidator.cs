namespace BrewApp.Core.Recipes;

public static class IbuShareValidator
{
    public static void Validate(IReadOnlyCollection<BoilHopShare> shares)
    {
        ArgumentNullException.ThrowIfNull(shares);

        if (shares.Count == 0)
        {
            throw new ArgumentException("At least one bittering hop share is required.", nameof(shares));
        }

        if (shares.Any(share => share is null || string.IsNullOrWhiteSpace(share.Name)))
        {
            throw new ArgumentException("Each bittering hop share must have a name.", nameof(shares));
        }

        if (shares.Any(share => share.IbuPercentage <= 0))
        {
            throw new ArgumentException("IBU percentages must be greater than zero.", nameof(shares));
        }

        if (shares.Sum(share => share.IbuPercentage) != 100m)
        {
            throw new ArgumentException("IBU percentages must sum to exactly 100%.", nameof(shares));
        }
    }
}
