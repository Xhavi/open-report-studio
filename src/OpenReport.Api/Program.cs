using System.Xml;
using System.Xml.Linq;
using System.Globalization;
using System.Text;
var app = WebApplication.CreateBuilder(args).Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapPost("/api/import", (ImportRequest req) => {
    try { return Results.Ok(Importer.Read(req.Xml)); }
    catch (Exception e) when (e is XmlException or FormatException or ArgumentException or InvalidOperationException) { return Results.BadRequest(new { error = e.Message }); }
});
app.MapPost("/api/pdf", (Report report) => {
    try { return Results.File(Pdf.Render(report), "application/pdf", "report.pdf"); }
    catch (ArgumentException e) { return Results.BadRequest(new { error = e.Message }); }
});
app.Run();
record ImportRequest(string Xml);
record Label(string Text, double X, double Y, double Width, double Height, double FontSize);
record Report(double Width, double Height, List<Label> Labels, List<string> Warnings);
static class Importer {
    static double Num(string? s, double fallback) => s == null ? fallback : double.Parse(s, CultureInfo.InvariantCulture);
    static double[] Pair(string? s, string fallback) => (s ?? fallback).Split(',').Select(x => Num(x, 0)).ToArray();
    public static Report Read(string xml) {
        if (string.IsNullOrWhiteSpace(xml) || xml.Length > 2_000_000) throw new ArgumentException("XML vacío o demasiado grande.");
        using var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 2_000_000 });
        var root = XDocument.Load(reader).Root ?? throw new FormatException("Sin raíz XML.");
        var warnings = new List<string>(); var labels = new List<Label>();
        double scale = 72.0 / 100;
        double width = Num((string?)root.Attribute("PageWidth"), 850)*scale, height = Num((string?)root.Attribute("PageHeight"), 1100)*scale;
        double offset = 36;
        var bands = root.Elements().FirstOrDefault(x=>x.Name.LocalName=="Bands");
        if (bands == null) warnings.Add("No se encontraron bandas.");
        foreach(var band in bands?.Elements() ?? Enumerable.Empty<XElement>()) {
            var type = (string?)band.Attribute("ControlType") ?? "";
            if (!type.EndsWith("Band")) warnings.Add("Banda desconocida: "+type);
            if (type.Contains("Detail") || type.Contains("Footer") || type.Contains("Group")) warnings.Add("Banda reproducida una sola vez en orden XML: "+type);
            var controls = band.Elements().FirstOrDefault(x=>x.Name.LocalName=="Controls");
            foreach(var control in controls?.Elements() ?? Enumerable.Empty<XElement>()) {
                var kind = (string?)control.Attribute("ControlType") ?? "";
                if (!kind.EndsWith("XRLabel")) { warnings.Add("Componente no compatible: "+kind); continue; }
                var pos = Pair((string?)control.Attribute("LocationFloat"), "0,0");
                var size = Pair((string?)control.Attribute("SizeF"), "100,20");
                if(pos.Length!=2 || size.Length!=2) throw new FormatException("Coordenadas inválidas.");
                if(control.HasElements) warnings.Add("Propiedades anidadas no interpretadas: "+((string?)control.Attribute("Name")));
                labels.Add(new Label((string?)control.Attribute("Text") ?? "", 36+pos[0]*scale, offset+pos[1]*scale, size[0]*scale,size[1]*scale,10));
            }
            offset += Num((string?)band.Attribute("HeightF"), 30)*scale;
        }
        warnings.Add("Prototipo: página única, fuente Helvetica, márgenes fijos, unidades de centésimas de pulgada; sin datos dinámicos ni estilos originales.");
        return new Report(width,height,labels,warnings);
    }
}
static class Pdf {
    static string N(double n) => n.ToString("0.###",CultureInfo.InvariantCulture);
    static string Escape(string s) => new string(s.Select(c=>c>=32 && c<=126?c:'?').ToArray()).Replace("\\","\\\\").Replace("(","\\(").Replace(")","\\)");
    public static byte[] Render(Report r) {
        if(!double.IsFinite(r.Width)||!double.IsFinite(r.Height)||r.Width<1||r.Height<1||r.Width>3000||r.Height>3000||r.Labels==null||r.Labels.Count>1000) throw new ArgumentException("Dimensiones o cantidad de objetos inválidas.");
        var content = new StringBuilder();
        foreach(var l in r.Labels) {
            if(l.Text==null||l.Text.Length>10000||new[]{l.X,l.Y,l.Width,l.Height,l.FontSize}.Any(x=>!double.IsFinite(x)||Math.Abs(x)>10000)||l.FontSize<=0) throw new ArgumentException("Etiqueta inválida.");
            content.AppendLine($"BT /F1 {N(l.FontSize)} Tf 1 0 0 1 {N(l.X)} {N(r.Height-l.Y-l.FontSize)} Tm ({Escape(l.Text)}) Tj ET");
        }
        var stream=content.ToString();
        string[] objs=["<< /Type /Catalog /Pages 2 0 R >>","<< /Type /Pages /Kids [3 0 R] /Count 1 >>",$"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {N(r.Width)} {N(r.Height)}] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>","<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",$"<< /Length {Encoding.ASCII.GetByteCount(stream)} >>\nstream\n{stream}endstream"];
        using var ms=new MemoryStream(); void Write(string s)=>ms.Write(Encoding.ASCII.GetBytes(s));
        Write("%PDF-1.4\n"); var offsets=new List<long>();
        for(int i=0;i<objs.Length;i++){offsets.Add(ms.Position);Write($"{i+1} 0 obj\n{objs[i]}\nendobj\n");}
        var xref=ms.Position;Write($"xref\n0 {objs.Length+1}\n0000000000 65535 f \n");
        foreach(var o in offsets) Write($"{o:D10} 00000 n \n");
        Write($"trailer\n<< /Size {objs.Length+1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return ms.ToArray();
    }
}