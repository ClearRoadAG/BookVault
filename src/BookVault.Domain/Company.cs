namespace BookVault.Domain;

public sealed record CompanyProfile(string Name, string? LegalName, string Country,
    string Currency, int Precision, string TimeZone, int FiscalMonth, int FiscalDay, bool Active = true)
{
    public void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Name);
        if (Country is not { Length: 2 } || !Country.All(char.IsAsciiLetterUpper)
            || Currency is not { Length: 3 } || !Currency.All(char.IsAsciiLetterUpper)
            || Precision is < 0 or > 8)
            throw new ArgumentException("Invalid country, currency or precision.");
        _ = new DateOnly(2001, FiscalMonth, FiscalDay);
        _ = TimeZoneInfo.FindSystemTimeZoneById(TimeZone);
    }
}

public sealed record Company(Guid Id, CompanyProfile Profile, DateTime CreatedUtc,
    DateTime ModifiedUtc, long Version);

public static class Money
{
    public static long Encode(decimal amount, int scale)
    {
        var rounded = decimal.Round(amount, scale, MidpointRounding.ToEven);
        if (rounded != amount || scale > 8) throw new ArgumentException("Excess precision.");
        while (scale-- > 0) amount *= 10m;
        return checked((long)amount);
    }

    public static decimal Decode(long units, int scale)
    {
        if (scale is < 0 or > 8) throw new ArgumentOutOfRangeException(nameof(scale));
        decimal value = units;
        while (scale-- > 0) value /= 10m;
        return value;
    }
}
