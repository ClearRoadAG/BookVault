using System.Globalization;

namespace BookVault.Domain;

public static class ReferenceAmount
{
    // A signed Int64 in minor units needs at most 19 digits. Bound input before decimal parsing can round.
    public static decimal Parse(string input)
    {
        if (input.Length > 28 || input.Any(c => c != '.' && !char.IsAsciiDigit(c)) ||
            !decimal.TryParse(input, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
            throw new ArgumentException("Enter up to 28 characters using digits and a decimal point.");
        return value;
    }
}
