using BookVault.Application;
using static BookVault.Infrastructure.NormalizeRows;

namespace BookVault.Infrastructure;

internal static class Reconcile
{
    static string F(this HistoricalRow r, string key) => r.Fields.GetValueOrDefault(key, "");
    static decimal N(this HistoricalRow r, string key = "Amount") => r.F(key) == "" ? 0 : decimal.Parse(r.F(key), Culture);
    static string Print(decimal n) => n.ToString(Culture);
    public static CheckResult[] Check(HistoricalRow[] rows)
    {
        List<CheckResult> result = [];
        void Test(string title, string ids, decimal expected, decimal actual)
        {
            result.Add(new(title, ids, Print(expected), Print(actual), Print(actual - expected),
                expected == actual ? "Passed" : "Failed", expected == actual ? "Matched" : "Open · review missing lines, currency, sign or mapping"));
        }
        void Unknown(string title, string ids = "", string source = "", string value = "") =>
            result.Add(new(title, ids, source, value, "", "Not verifiable", "Independent control unavailable"));
        var valid = rows.Where(r => r.Status is "Ready" or "Probable").ToArray();
        Test("Record count", "All", rows.Length, valid.Length);
        foreach (var field in new[] { "Customer", "Vendor", "Account", "Class", "Item", "TaxCode" })
        {
            var directory = valid.Where(r => r.F("Type") == field).SelectMany(r => new[] { r.F("Id"), r.F("Name") }).ToHashSet();
            var refs = valid.Where(r => r.F(field) != "").ToArray();
            if (refs.Length == 0) continue;
            if (directory.Count == 0) Unknown(field + " references", "Source directory absent");
            else foreach (var reference in refs.Where(r => !directory.Contains(r.F(field))))
                Test(field + " reference", reference.Origin, 1, 0);
        }
        var parents = valid.Where(r => r.F("Parent") == "").ToLookup(r => r.F("Id"));
        var children = valid.Where(r => r.F("Parent") != "").ToLookup(r => r.F("Parent"));
        foreach (var group in children)
        {
            var heads = parents[group.Key].Where(r => r.F("Type") is "Journal" or "Invoice" or "Bill" or "Check" or "Payment" or "Transfer" or "Expense").ToArray();
            Test("Unique parent", group.Key, 1, heads.Length);
            if (heads.Length != 1) continue;
            var head = heads[0];
            Test("Line currencies and types", group.Key, 0, group.Count(r => r.F("Currency") != head.F("Currency") ||
                !(r.F("Type") == "Split" || r.F("Type") == "JournalLine" && head.F("Type") == "Journal" ||
                r.F("Type") == "InvoiceLine" && head.F("Type") == "Invoice")));
            var sum = group.Sum(r => r.N());
            if (group.Any(r => r.F("Type") == "Split") && !group.All(r => r.F("Type") == "Split"))
                Test("Mixed split conventions", group.Key, 0, 1);
            if (group.All(r => r.F("Type") == "Split")) Test("Signed splits", group.Key, -head.N(), sum);
            else if (head.F("Type") == "Invoice") Test("Invoice including tax", group.Key, head.N(), sum);
            else
            {
                Test("Journal debits / credits", group.Key, group.Sum(r => r.N("Debit")), group.Sum(r => r.N("Credit")));
                Test("Journal net", group.Key, 0, sum);
            }
            if (head.F("TaxTotal") != "") Test("Tax", group.Key, head.N("TaxTotal"), group.Sum(r => r.N("Tax")));
        }
        foreach (var r in valid.Where(r => r.F("Type") == "Journal" && !children.Contains(r.F("Id"))))
            Test("Journal needs lines", r.F("Id"), 1, 0);
        foreach (var group in valid.GroupBy(r => (Type: r.F("Type"), Currency: r.F("Currency"))))
        {
            var id = group.Key.Type + " " + group.Key.Currency;
            foreach (var field in new[] { "Amount", "Debit", "Credit", "Tax", "Outstanding" })
            {
                if (!group.Any(r => r.F(field) != "")) continue;
                var sum = group.Sum(r => r.N(field));
                var controls = group.Where(r => r.F("Total") != "").ToArray();
                if (field == "Amount" && controls.Length > 1) Test(id + " ambiguous total", id, 1, controls.Length);
                else if (field == "Amount" && controls.Length == 1) Test(id + " total", id, controls[0].N("Total"), sum);
                else Unknown(id + " " + field, id, "", Print(sum));
            }
        }
        foreach (var g in valid.Where(r => r.F("Type") == "Bank").GroupBy(r => (r.F("Institution"), r.F("Account"), r.F("Currency"))))
        {
            var openings = g.Where(r => r.F("Opening") != "").Select(r => r.N("Opening")).Distinct().ToArray();
            var closings = g.Where(r => r.F("Closing") != "").Select(r => r.N("Closing")).Distinct().ToArray();
            if (openings.Length == 1 && closings.Length == 1) Test("Bank closing", g.Key.ToString(), closings[0], openings[0] + g.Sum(r => r.N()));
            else if (openings.Length > 1 || closings.Length > 1) Test("Conflicting bank controls", g.Key.ToString(), 1, Math.Max(openings.Length, closings.Length));
            else Unknown("Bank closing", g.Key.ToString(), closings.Length == 1 ? Print(closings[0]) : "");
        }
        foreach (var field in new[] { "Customer", "Vendor", "Account" })
            foreach (var g in valid.Where(r => r.F(field) != "" && r.F("Type") is "Invoice" or "Payment" or "Bill" or "Expense" or "JournalLine")
                .GroupBy(r => (r.F(field), r.F("Currency"))))
            {
                var controls = g.Where(r => r.F("Opening") != "" && r.F("Closing") != "").ToArray();
                if (controls.Length == 1) Test(field + " closing", g.Key.ToString(), controls[0].N("Closing"), controls[0].N("Opening") + g.Sum(r => r.N()));
                else Unknown(field + " closing", g.Key.ToString());
            }
        return result.ToArray();
    }
}
