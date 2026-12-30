using BookVault.Application;
using static BookVault.Infrastructure.Input;

namespace BookVault.Infrastructure;

internal sealed class Iif : IAdapter
{
    public bool Handles(string extension) => extension == ".iif";
    public Batch Parse(byte[] bytes, Mapping m, CancellationToken token)
    {
        Dictionary<string, string[]> headers = [];
        List<Raw> rows = [];
        string? parent = null;
        int splits = 0, n = 0;
        foreach (var line in Decode(bytes, m).Split('\n'))
        {
            n++;
            token.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = line.TrimEnd('\r').Split('\t');
            var tag = parts[0];
            Require(parts.Length <= 100 && rows.Count < 50000 && parts.All(x => x.Length <= 4096), "IIF limits.");
            if (tag.StartsWith('!')) { headers[tag[1..]] = parts[1..]; continue; }
            if (tag == "ENDTRNS")
            {
                Require(parent != null && splits > 0 && parts.Skip(1).All(string.IsNullOrEmpty), "Invalid ENDTRNS.");
                parent = null; continue;
            }
            Require((tag == "SPL") == (parent != null), $"Broken group at {n}.");
            var names = headers.GetValueOrDefault(tag) ?? [];
            var raw = parts.Skip(1).Index().ToDictionary(x => names.ElementAtOrDefault(x.Index) ?? $"Extra{x.Index}", x => x.Item);
            raw.Add("Record", tag);
            string Get(string k) => raw.GetValueOrDefault(k, "");
            string kind = tag switch
            {
                "ACCNT" => "Account",
                "CUST" => "Customer",
                "VEND" => "Vendor",
                "EMP" => "Employee",
                "INVITEM" => "Item",
                "CLASS" => "Class",
                "SPL" => "Split",
                "TRNS" => Get("TRNSTYPE") switch
                {
                    "GENERAL JOURNAL" => "Journal",
                    "INVOICE" => "Invoice",
                    "PAYMENT" => "Payment",
                    "BILL" => "Bill",
                    "CHECK" => "Check",
                    "TRANSFER" => "Transfer",
                    _ => "Unsupported"
                },
                _ => "Unsupported"
            };
            var id = tag switch { "TRNS" => Get("TRNSID"), "SPL" => Get("SPLID"), _ => Get("NAME") };
            Dictionary<string, string> fields = new()
            {
                ["Type"] = kind,
                ["Id"] = id,
                ["Parent"] = parent ?? "",
                ["Date"] = Get("DATE"),
                ["Amount"] = Get("AMOUNT"),
                ["Account"] = Get("ACCNT"),
                ["Reference"] = Get("DOCNUM"),
                ["Name"] = Get("NAME"),
                ["Description"] = Get("MEMO"),
                ["Currency"] = Get("CURRENCY")
            };
            if (tag == "TRNS") { parent = id; splits = 0; }
            if (tag == "SPL") splits++;
            rows.Add(new(n.ToString(), raw, fields));
        }
        Require(parent == null && rows.Count > 0, "Empty or incomplete IIF.");
        return new([], rows);
    }
}
