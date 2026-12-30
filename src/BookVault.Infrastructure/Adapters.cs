using BookVault.Application;
using System.Xml;
using System.Xml.Linq;
using System.Text;

namespace BookVault.Infrastructure;

internal record Raw(string Origin, Dictionary<string, string> Data, Dictionary<string, string>? Canonical = null);
internal record Batch(string[] Sheets, List<Raw> Rows);
internal interface IAdapter
{
    bool Handles(string extension);
    Batch Parse(byte[] bytes, Mapping map, CancellationToken token);
}
internal static class Input
{
    public static void Require(bool valid, string reason)
    {
        if (!valid) throw new InvalidDataException(reason);
    }
    public static string Decode(byte[] bytes, Mapping m)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var text = m.Encoding switch
        {
            "utf-8" => new UTF8Encoding(false, true).GetString(bytes),
            "1252" => Encoding.GetEncoding(1252).GetString(bytes),
            _ => throw new InvalidDataException("Select utf-8 or 1252.")
        };
        Require(!text.Contains('\0'), "Binary input.");
        return text.TrimStart('\uFEFF');
    }
    public static XElement Xml(Stream stream)
    {
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            XmlResolver = null,
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = 12000000
        });
        var doc = new XDocument();
        XContainer parent = doc;
        int nodes = 0;
        while (reader.Read())
        {
            Require(reader.Depth < 64 && ++nodes < 600000, "XML complexity limit.");
            if (reader.NodeType == XmlNodeType.Element)
            {
                var e = new XElement(reader.LocalName);
                if (reader.MoveToFirstAttribute())
                {
                    do { if (reader.Prefix != "xmlns" && reader.Name != "xmlns") e.Add(new XAttribute(reader.LocalName, reader.Value)); }
                    while (reader.MoveToNextAttribute());
                    reader.MoveToElement();
                }
                parent.Add(e);
                if (!reader.IsEmptyElement) parent = e;
            }
            else if (reader.NodeType == XmlNodeType.EndElement) parent = (XContainer?)parent.Parent ?? doc;
            else if (reader.NodeType is XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.SignificantWhitespace) parent.Add(reader.Value);
        }
        return doc.Root ?? throw new InvalidDataException("Missing root.");
    }
}
