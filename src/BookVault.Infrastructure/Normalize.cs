using BookVault.Application;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BookVault.Infrastructure;

internal static class NormalizeRows
{
    static readonly string[] Money = ["Amount", "Debit", "Credit", "Tax", "Rate", "Opening", "Closing", "Outstanding", "Total", "TaxTotal"];
    static readonly string[] Targets = [..Money,"Type","Id","Name","Reference","Description","Parent","Account",
        "Currency","Date","Party","Institution","Class","TaxCode","AccountType","Item","Customer","Vendor"];
    internal static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
    internal static HistoricalRow Map(Raw row, Mapping m)
    {
        var f = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        List<string> issues = [], warnings = [];
        if (row.Canonical != null)
        {
            foreach (var pair in row.Canonical) f.Add(pair.Key, pair.Value.Trim());
            warnings.Add("Review source fields retained alongside normalized fields: " + string.Join(", ", row.Data.Keys));
        }
        else foreach (var (source, value) in row.Data)
        {
            var target = m.Columns?.GetValueOrDefault(source) ?? source;
            var key = Targets.FirstOrDefault(t => t.Equals(target, StringComparison.OrdinalIgnoreCase));
            if (key == null) { warnings.Add("Unmapped " + source); continue; }
            if (!f.TryAdd(key, value.Trim())) issues.Add("Multiple columns for " + key);
        }
        string Get(string k) => f.GetValueOrDefault(k, "");
        if (Get("Type") == "") f["Type"] = m.Type.Trim();
        if (Get("Currency") == "") f["Currency"] = m.Currency.Trim();
        f["Currency"] = Get("Currency").ToUpperInvariant();
        bool known = Enum.GetNames<Kind>().Any(x => x.Equals(Get("Type"), StringComparison.OrdinalIgnoreCase))
            && !Get("Type").Equals("Unsupported", StringComparison.OrdinalIgnoreCase);
        Kind kind = known ? Enum.Parse<Kind>(Get("Type"), true) : Kind.Unsupported;
        f["Type"] = kind.ToString();
        bool financial = kind is >= Kind.Journal and <= Kind.Bank or Kind.Opening or Kind.Check or Kind.Transfer or Kind.Split or Kind.Balance;
        void Need(string key) { if (Get(key) == "") issues.Add("Missing " + key); }
        Need("Id");
        if (kind == Kind.JournalLine && Get("Debit") == "" && Get("Credit") == "") issues.Add("Supply journal debit or credit");
        if (!known) issues.Add("Unsupported Type");
        if (financial)
        {
            Need("Date");
            if (Get("Debit") == "" && Get("Credit") == "" && kind != Kind.Journal) Need("Amount");
            if (kind == Kind.Journal && row.Canonical != null) Need("Amount");
            if (kind is Kind.Bank or Kind.Opening or Kind.Balance or Kind.JournalLine or Kind.Split) Need("Account");
        }
        else if (known) Need("Name");
        if (kind is Kind.Split or Kind.InvoiceLine or Kind.JournalLine) Need("Parent");
        if (row.Canonical == null && m.Columns != null)
            foreach (var column in m.Columns.Keys.Where(k => !row.Data.ContainsKey(k))) issues.Add("Missing mapped column " + column);
        if (Get("Date") != "")
        {
            var date = Get("Date");
            DateOnly day;
            if (m.DateFormat == "Excel1900" && int.TryParse(date, out int serial) && serial is > 0 and < 2958466 and not 60)
                day = new DateOnly(1899, 12, 31).AddDays(serial > 60 ? serial - 1 : serial);
            else if (!DateOnly.TryParseExact(date, [m.DateFormat, "yyyyMMdd", "yyyy-MM-dd"], Culture, DateTimeStyles.None, out day))
                issues.Add("Invalid Date");
            if (day != default) f["Date"] = day.ToString("yyyy-MM-dd", Culture);
        }
        if ((financial || Money.Any(k => Get(k) != "") || Get("Currency") != "") && !Regex.IsMatch(Get("Currency"), "^[A-Z]{3}$"))
            issues.Add("Currency requires three letters");
        foreach (var key in Money.Where(k => Get(k) != ""))
        {
            var value = Get(key);
            if (value.StartsWith('(') && value.EndsWith(')')) value = "-" + value[1..^1];
            if (Get("Currency") == "USD") value = Regex.Replace(value, @"^(-?)\$", "$1");
            if (m.Separator == ",") value = value.Replace(',', '.');
            if (m.Separator is not ("." or ",") || m.Separator == "," && Get(key).Contains('.') ||
                !Regex.IsMatch(value, @"^[+-]?[0-9]{1,14}(\.[0-9]{1,8})?$"))
                issues.Add("Invalid or excessive precision " + key);
            else f[key] = decimal.Parse(value, Culture).ToString(Culture);
        }
        if (issues.Count == 0 && (Get("Debit") != "" || Get("Credit") != ""))
        {
            decimal Side(string k) => Get(k) == "" ? 0 : decimal.Parse(Get(k), Culture);
            var d = Side("Debit"); var c = Side("Credit");
            if (d < 0 || c < 0 || d != 0 && c != 0 || Get("Amount") != "" && Side("Amount") != d - c) issues.Add("Check debit/credit");
            else f["Amount"] = (d - c).ToString(Culture);
        }
        string Key(params string[] parts) => JsonSerializer.Serialize(parts);
        var identity = Key(Get("Type"), kind == Kind.Bank ? Get("Institution") : "", kind == Kind.Bank ? Get("Account") : "", Get("Id"));
        var signature = Key(Get("Type"), Get("Account"), Get("Date"), Get("Currency"),
            decimal.TryParse(Get("Amount"), NumberStyles.Number, Culture, out var a) ? a.ToString("G29", Culture) : "",
            Get("Reference"), Get("Party"), Get("Name"), Get("Customer"), Get("Vendor"), Get("Parent"));
        return new(row.Origin, row.Data, f, identity, signature, !known ? "Unsupported" : issues.Count > 0 ? "Invalid" : "Ready",
            string.Join("; ", issues.Concat(warnings)));
    }
}
