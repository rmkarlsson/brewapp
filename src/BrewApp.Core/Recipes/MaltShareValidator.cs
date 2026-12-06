namespace BrewApp.Core.Recipes;

public static class MaltShareValidator
{
    public static void Validate(IReadOnlyCollection<MaltShare> shares)
    {
        ArgumentNullException.ThrowIfNull(shares);

        if (shares.Count == 0)
        {
            throw new ArgumentException("At least one malt share is required.", nameof(shares));
        }

        if (shares.Any(share => share is null || string.IsNullOrWhiteSpace(share.Name)))
        {
            throw new ArgumentException("Each malt share must have a name.", nameof(shares));
        }

        if (shares.Any(share => share.Percentage <= 0))
        {
            throw new ArgumentException("Malt percentages must be greater than zero.", nameof(shares));
        }

        if (shares.Sum(share => share.Percentage) != 100m)
        {
            throw new ArgumentException("Malt percentages must sum to exactly 100%.", nameof(shares));
        }
    }
}
