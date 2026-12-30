using System.Globalization;
using System.Text;
using BookVault.Application;
namespace BookVault.Desktop;

internal static class Output
{
    public static string Invoice(Books books,string company,string? number)
    {
        var rows=books.Events.Where(e=>e.Document==number).ToArray();
        var draft=rows.SingleOrDefault(e=>e.Input.Action==Work.Invoice);
        if(draft==null || !rows.Any(e=>e.Input.Action==Work.Post))
            throw new ArgumentException("Select a posted sales invoice in History.");
        var d=draft.Input;
        var p=draft.PartySnapshot!;
        var text=new StringBuilder().AppendLine(company).AppendLine($"Invoice {number}   {books.Currency}")
            .AppendLine($"Issued {d.Date:yyyy-MM-dd}   Due {d.Due:yyyy-MM-dd}").AppendLine($"{p.Number}  {p.Name}")
            .AppendLine(p.BillTo is Address b?$"{b.Street}, {b.City}, {b.Region} {b.Postal}, {b.Country}":p.Billing).AppendLine(p.Registration).AppendLine();
        if(rows.Any(e=>e.Input.Action==Work.Reverse && e.Input.Reference==number)) text.AppendLine("REVERSED");
        foreach(var l in d.Lines!)
            text.AppendLine($"{l.Description}  {l.Quantity} x {l.Price}  discount {l.Discount}  {l.Taxes} {(l.Inclusive?"included":"extra")}");
        text.AppendLine($"Subtotal {draft.Total-draft.Taxes.Sum(t=>t.Value)}");
        foreach(var t in draft.Taxes) text.AppendLine($"Line {t.Line}  {t.Class} {t.Percent}%  {t.Value}");
        return text.AppendLine($"Total {draft.Total}   Outstanding {rows.Sum(e=>e.DueChange)}").ToString();
    }
    public static string Rows(string caption,Figure[] rows,bool csv)
    {
        string Cell(string s)
        {
            if(!csv) return s;
            if(s.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@') s="'"+s;
            return "\""+s.Replace("\"","\"\"")+"\"";
        }
        var sb=new StringBuilder().AppendLine(Cell(caption));
        void Row(params string[] values)=>sb.AppendLine(string.Join(csv?",":" | ",values));
        Row("Code","Description","Opening","Debit","Credit","Balance","Source","Date","Document");
        string Amount(decimal x)=>x.ToString(CultureInfo.InvariantCulture);
        foreach(var r in rows) Row(Cell(r.Code),Cell(r.Description),Amount(r.Opening),Amount(r.Debit),Amount(r.Credit),
            Amount(r.Balance),Cell(r.Source),r.Date?.ToString("yyyy-MM-dd")??"",Cell(r.Document));
        return sb.ToString();
    }
    // Fixed-width landscape pages. Reject unsupported glyphs instead of silently substituting.
    public static byte[] Pdf(string content)
    {
        content=content.Replace("·","-").Replace("\r","").Replace("\t"," ");
        if(content.Any(c=>c>255 || c!='\n' && char.IsControl(c))) throw new ArgumentException("PDF supports Latin-1 only.");
        var pages=content.Split('\n').SelectMany(s=>s.Length==0?new[]{""}:s.Chunk(140).Select(a=>new string(a))).Chunk(48).ToArray();
        var pdf=new StringBuilder("%PDF-1.4\n");
        var offsets=new List<int>();
        void Obj(string body)
        {
            offsets.Add(pdf.Length);
            pdf.Append($"{offsets.Count} 0 obj\n{body}\nendobj\n");
        }
        Obj("<< /Type /Catalog /Pages 2 0 R >>");
        Obj($"<< /Type /Pages /Count {pages.Length} /Kids [{string.Join(" ",pages.Select((_,i)=>$"{4+2*i} 0 R"))}] >>");
        Obj("<< /Type /Font /Subtype /Type1 /BaseFont /Courier /Encoding /WinAnsiEncoding >>");
        foreach(var page in pages)
        {
            Obj($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] /Resources << /Font << /F1 3 0 R >> >> /Contents {offsets.Count+2} 0 R >>");
            var stream="BT /F1 9 Tf 32 561 Td 11 TL\n"+string.Concat(page.Select(s=>"("+s.Replace("\\","\\\\").Replace("(","\\(").Replace(")","\\)")+") Tj T*\n"))+"ET\n";
            Obj($"<< /Length {stream.Length} >>\nstream\n{stream}endstream");
        }
        int start=pdf.Length;
        pdf.Append($"xref\n0 {offsets.Count+1}\n0000000000 65535 f \n");
        foreach(int offset in offsets) pdf.Append($"{offset:D10} 00000 n \n");
        pdf.Append($"trailer\n<< /Size {offsets.Count+1} /Root 1 0 R >>\nstartxref\n{start}\n%%EOF\n");
        return Encoding.Latin1.GetBytes(pdf.ToString());
    }
}
