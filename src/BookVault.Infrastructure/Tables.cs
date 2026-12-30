using BookVault.Application;
using Microsoft.VisualBasic.FileIO;
using System.IO.Compression;
using System.Xml.Linq;
using static BookVault.Infrastructure.Input;

namespace BookVault.Infrastructure;

internal sealed class Tables : IAdapter
{
    public bool Handles(string extension) => extension is ".csv" or ".xlsx";
    public Batch Parse(byte[] bytes, Mapping m, CancellationToken token)
    {
        if (bytes.AsSpan().StartsWith("PK"u8)) return Workbook(bytes, m, token);
        var text = Decode(bytes, m);
        var line = text.Split('\n').ElementAtOrDefault(m.Header - 1) ?? "";
        var delimiter = new[] { ",", ";", "\t", "|" }.MaxBy(d => line.Count(c => c == d[0]))!;
        using var reader = new TextFieldParser(new StringReader(text)) { TrimWhiteSpace = false };
        reader.SetDelimiters(delimiter);
        IEnumerable<(int, string[])> Rows()
        {
            int n = 0;
            while (!reader.EndOfData) yield return (++n, reader.ReadFields()!);
        }
        return Read(Rows(), m, [], token);
    }
    static Batch Read(IEnumerable<(int, string[])> rows, Mapping m, string[] sheets, CancellationToken token)
    {
        string[]? headers = null;
        List<Raw> result = [];
        long size = 0;
        foreach (var (n, cells) in rows)
        {
            token.ThrowIfCancellationRequested();
            Require(cells.Length <= 128 && cells.All(x => x.Length <= 8192) &&
                (size += cells.Sum(x => x.Length + 16)) <= 16000000 && result.Count < 50000, "Table size limit.");
            if (n < m.Header) continue;
            if (headers == null)
            {
                headers = cells.Select(s => s.Trim()).ToArray();
                Require(n == m.Header && headers.Length > 0 && headers.All(x => x.Length is > 0 and <= 128) &&
                    headers.Distinct(StringComparer.OrdinalIgnoreCase).Count() == headers.Length, "Check header row.");
                continue;
            }
            if (cells.All(string.IsNullOrWhiteSpace)) continue;
            Require(cells.Length <= headers.Length && (sheets.Length > 0 || cells.Length == headers.Length), $"Column count at row {n}.");
            result.Add(new(n.ToString(), headers.Index().ToDictionary(x => x.Item, x => cells.ElementAtOrDefault(x.Index) ?? "")));
        }
        Require(result.Count > 0, "No rows under header.");
        return new(sheets, result);
    }
    static Batch Workbook(byte[] bytes, Mapping m, CancellationToken token)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes));
        Require(zip.Entries.Count <= 256 && zip.Entries.Sum(e => e.Length) <= 24000000 &&
            zip.Entries.All(e => e.Length <= 12000000 && e.Length <= 250 * e.CompressedLength + 4096 &&
            !e.FullName.EndsWith(".bin", StringComparison.OrdinalIgnoreCase)) &&
            zip.Entries.Select(e => e.FullName).Distinct().Count() == zip.Entries.Count, "Unsafe workbook.");
        XElement Load(string path)
        {
            using var stream = (zip.GetEntry(path) ?? throw new InvalidDataException("Missing workbook part.")).Open();
            return Xml(stream);
        }
        var links = Load("xl/_rels/workbook.xml.rels").Elements().ToDictionary(x => (string)x.Attribute("Id")!, x => (string)x.Attribute("Target")!);
        var sheets = Load("xl/workbook.xml").Descendants("sheet").ToDictionary(x => (string)x.Attribute("name")!, x => links[(string)x.Attribute("id")!]);
        Require(sheets.Count > 0, "Workbook has no sheets.");
        if (m.Sheet == "" && sheets.Count > 1) return new(sheets.Keys.ToArray(), []);
        var name = m.Sheet == "" ? sheets.Keys.First() : m.Sheet;
        var path = sheets[name];
        var shared = zip.GetEntry("xl/sharedStrings.xml") == null ? [] : Load("xl/sharedStrings.xml").Elements("si").Select(x => x.Value).ToArray();
        var sheet = Load(path.StartsWith('/') ? path[1..] : "xl/" + path);
        IEnumerable<(int, string[])> Rows()
        {
            foreach (var row in sheet.Descendants("row"))
            {
                List<string> cells = [];
                foreach (var c in row.Elements("c"))
                {
                    int i = 0;
                    foreach (var ch in ((string)c.Attribute("r")!).TakeWhile(char.IsAsciiLetterUpper)) i = checked(i * 26 + ch - 64);
                    Require(i > cells.Count && i <= 128, "Invalid column.");
                    while (cells.Count < i - 1) cells.Add("");
                    var v = c.Element("v")?.Value;
                    Require(c.Element("f") == null || !string.IsNullOrEmpty(v), "Formula has no cached result.");
                    cells.Add((string?)c.Attribute("t") switch
                    {
                        "s" => shared[int.Parse(v!)],
                        "inlineStr" => c.Element("is")!.Value,
                        "e" => throw new InvalidDataException("Cell error."),
                        _ => v ?? ""
                    });
                }
                yield return ((int)row.Attribute("r")!, cells.ToArray());
            }
        }
        return Read(Rows(), m, sheets.Keys.ToArray(), token);
    }
}
