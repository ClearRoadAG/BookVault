using System.Text;
using System.Text.RegularExpressions;
using BookVault.Application;
using static BookVault.Infrastructure.Input;

namespace BookVault.Infrastructure;

internal sealed class BankFeed : IAdapter
{
    public bool Handles(string extension) => extension is ".ofx" or ".qbo";
    public Batch Parse(byte[] bytes, Mapping m, CancellationToken token)
    {
        var text = Decode(bytes, m);
        if (text.TrimStart().StartsWith("OFXHEADER:100", StringComparison.Ordinal))
        {
            int start = text.IndexOf("<OFX>", StringComparison.Ordinal);
            Require(start > 0 && text[..start].Contains("VERSION:1"), "Expected OFX 1 header.");
            text = Regex.Replace(text[start..], @"<([A-Z0-9_.]+)>([^<]+)(?=<)", x =>
                string.IsNullOrWhiteSpace(x.Groups[2].Value) ||
                text.AsSpan(start + x.Index + x.Length).StartsWith("</" + x.Groups[1].Value + ">")
                    ? x.Value : x.Value + "</" + x.Groups[1].Value + ">", RegexOptions.None, TimeSpan.FromSeconds(2));
        }
        var root = Xml(new MemoryStream(Encoding.UTF8.GetBytes(text)));
        Require(root.Name == "OFX", "Expected OFX.");
        var statement = root.Descendants().Single(x => x.Name.LocalName is "STMTRS" or "CCSTMTRS");
        var account = statement.Elements().Single(x => x.Name.LocalName is "BANKACCTFROM" or "CCACCTFROM");
        Require(!root.Descendants().Any(x => x.Name.LocalName is "INVSTMTRS" or "CORRECTFITID" or "STMTTRNP" or "CORRECTACTION"),
            "Investment, pending and correction records require separate review.");
        var currency = statement.Element("CURDEF")?.Value ?? "";
        var list = statement.Elements("BANKTRANLIST").Single();
        Require(statement.Elements("LEDGERBAL").Count() <= 1 && statement.Elements("CURDEF").Count() == 1 &&
            account.Value.Length < 4096 && list.Elements("DTSTART").Count() <= 1 && list.Elements("DTEND").Count() <= 1,
            "Duplicate statement metadata.");
        Require(list.Elements().All(x => x.Name.LocalName is "STMTTRN" or "DTSTART" or "DTEND") &&
            root.Descendants("STMTTRN").Count() == list.Elements("STMTTRN").Count(), "Unsupported transaction section.");
        List<Raw> rows = [];
        long size = 0;
        foreach (var tr in list.Elements("STMTTRN"))
        {
            token.ThrowIfCancellationRequested();
            Require(rows.Count < 50000 && tr.Elements().All(x => !x.HasElements), "Nested transaction fields unsupported.");
            Require(tr.Elements().Count() <= 100 && account.Elements().Count() <= 32 &&
                tr.Elements().All(x => x.Value.Length < 8192), "Bank field limit.");
            var raw = tr.Elements().Concat(account.Elements()).ToDictionary(x => x.Name.LocalName, x => x.Value);
            raw.Add("CURDEF", currency);
            foreach (var field in list.Elements().Where(x => x.Name != "STMTTRN")) raw.Add(field.Name.LocalName, field.Value);
            foreach (var field in statement.Element("LEDGERBAL")?.Elements() ?? []) raw.Add(field.Name.LocalName, field.Value);
            Require((size += raw.Sum(x => x.Key.Length + x.Value.Length + 16)) < 16000000, "Statement size limit.");
            string Get(string name) => raw.GetValueOrDefault(name, "");
            string date = Get("DTPOSTED");
            Require(date.Length >= 8 && Get("ACCTID") != "" && Get("CURDEF") != "" && Get("TRNTYPE") != "", "Incomplete bank data.");
            rows.Add(new((rows.Count + 1).ToString(), raw, new()
            {
                ["Type"] = "Bank",
                ["Id"] = Get("FITID"),
                ["Account"] = Get("ACCTID"),
                ["Institution"] = Get("BANKID"),
                ["Date"] = date[..8],
                ["Amount"] = Get("TRNAMT"),
                ["Currency"] = currency,
                ["Name"] = Get("NAME"),
                ["Description"] = Get("MEMO"),
                ["Reference"] = Get("REFNUM"),
                ["Closing"] = Get("BALAMT")
            }));
        }
        Require(rows.Count > 0, "No bank transactions.");
        return new([], rows);
    }
}
