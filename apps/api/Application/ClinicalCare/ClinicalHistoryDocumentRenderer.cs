using ClinicaRamirez.Api.DTOs.ClinicalCare;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using PdfSharp.Fonts;
using SkiaSharp;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

/// <summary>In-memory, selectable A4 PDF. No temporary files, remote images or operating-system fonts.</summary>
public sealed class ClinicalHistoryDocumentRenderer
{
    private static readonly object FontLock = new();
    public byte[] Render(ClinicalHistoryDocumentData data)
    {
        lock (FontLock) { GlobalFontSettings.FontResolver ??= new DocumentFontResolver(); }
        var doc = new Document();
        doc.Info.Title = "Historia clínica odontológica";
        doc.Info.Author = data.ClinicName;
        var normal = doc.Styles[StyleNames.Normal]!;
        normal.Font.Name = "ClinicalHistory";
        normal.Font.Size = 9;
        normal.Font.Color = Color.Parse("#263B45");
        normal.ParagraphFormat.SpaceAfter = Unit.FromPoint(5);
        normal.ParagraphFormat.WidowControl = true;
        var heading = doc.Styles[StyleNames.Heading1]!;
        heading.Font.Size = 13;
        heading.Font.Color = Color.Parse("#087F8C");
        heading.ParagraphFormat.SpaceBefore = Unit.FromPoint(14);
        heading.ParagraphFormat.SpaceAfter = Unit.FromPoint(7);
        heading.ParagraphFormat.KeepWithNext = true;
        var section = doc.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.TopMargin = Unit.FromCentimeter(2.5);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(2.1);
        section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromCentimeter(2);
        var header = section.Headers.Primary.AddParagraph(data.ClinicName);
        header.Format.Font.Color = Color.Parse("#087F8C");
        header.Format.Font.Size = 11;
        header.Format.Borders.Bottom.Color = Color.Parse("#B89449");
        header.Format.Borders.Bottom.Width = Unit.FromPoint(.6);
        var footer = section.Footers.Primary.AddParagraph("CONFIDENCIAL · Historia clínica    |    Página ");
        footer.Format.Font.Size = 7;
        footer.AddPageField(); footer.AddText(" de "); footer.AddNumPagesField();
        footer.Format.Alignment = ParagraphAlignment.Center;
        if (data.Logo is { Length: > 0 })
        {
            using var bitmap = SKBitmap.Decode(data.Logo);
            if (bitmap is not null)
            {
                using var image = SKImage.FromBitmap(bitmap);
                using var png = image.Encode(SKEncodedImageFormat.Png, 100);
                var logo = section.AddImage("base64:" + Convert.ToBase64String(png.ToArray()));
                logo.LockAspectRatio = true;
                logo.Width = Unit.FromCentimeter(2.4);
                if (bitmap.Height > bitmap.Width) { logo.Height = Unit.FromCentimeter(2.4); logo.Width = Unit.FromCentimeter(2.4 * bitmap.Width / bitmap.Height); }
            }
        }
        section.AddParagraph(data.ClinicName, StyleNames.Heading1);
        section.AddParagraph(data.Contact);
        var title = section.AddParagraph("HISTORIA CLÍNICA ODONTOLÓGICA");
        title.Format.Font.Size = 19; title.Format.Font.Color = Color.Parse("#087F8C");
        section.AddParagraph(data.PatientName);
        section.AddParagraph($"Expediente: {data.PatientId}\nEmitido: {ClinicalDocumentDates.Format(data.GeneratedAt)}");
        section.AddParagraph("Copia del registro disponible al momento de emisión. Las anotaciones conservan su estado clínico; los campos ausentes no equivalen a resultados negativos.");
        foreach (var part in data.Sections) {
            if (part.Title.StartsWith("05", StringComparison.Ordinal))
                foreach (var chart in data.Charts) ClinicalDocumentOdontogram.Draw(section, chart);
            ClinicalDocumentLayout.Entries(section, part);
        }
        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();
        using var stream = new MemoryStream();
        renderer.PdfDocument.Save(stream, false);
        return stream.ToArray();
    }
    private sealed class DocumentFontResolver : IFontResolver
    {
        public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic) => new("ClinicalHistory", bold, italic);
        public byte[] GetFont(string faceName)
        {
            using var stream = typeof(ClinicalHistoryDocumentRenderer).Assembly.GetManifestResourceStream("ClinicalHistory.Font.ttf")!;
            using var buffer = new MemoryStream(); stream.CopyTo(buffer); return buffer.ToArray();
        }
    }
}
