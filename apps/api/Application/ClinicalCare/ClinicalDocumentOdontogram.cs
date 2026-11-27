using ClinicaRamirez.Api.DTOs.ClinicalCare;
using MigraDoc.DocumentObjectModel;
using SkiaSharp;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

internal static class ClinicalDocumentOdontogram
{
    // Crown/root silhouettes match the existing OdontogramChart ToothIllustration.
    public static void Draw(Section section, ClinicalDocumentChart chart)
    {
        section.AddParagraph("Odontograma · representación por pieza", StyleNames.Heading1);
        section.AddParagraph(chart.Caption);
        var groups = new[] { new[]{1,2}, new[]{5,6}, new[]{8,7}, new[]{4,3} }
            .Select(q=>chart.Teeth.Where(t=>q.Contains(t.Quadrant)).OrderBy(t=>t.Order).ToArray()).Where(r=>r.Length>0).ToArray();
        if (groups.Length == 0) { section.AddParagraph("Sin piezas registradas en el catálogo."); return; }
        using var bitmap = new SKBitmap(1120, groups.Length * 145);
        using var canvas = new SKCanvas(bitmap); canvas.Clear(SKColors.White);
        using var stroke = new SKPaint { Color = SKColor.Parse("#567B83"), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f };
        using var ink = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        using var font = new SKFont(SKTypeface.Default, 15);
        for (var row = 0; row < groups.Length; row++)
        {
            var teeth = groups[row]; var left = (1120 - teeth.Length * 68) / 2f;
            for (var col = 0; col < teeth.Length; col++)
            {
                var tooth = teeth[col]; canvas.Save(); canvas.Translate(left + col * 68, row * 145 + 8);
                var crown = tooth.Type switch {
                    "CANINE" => "M17 21 L30 7 L43 21 L40 35 Q30 40 20 35 Z",
                    "PREMOLAR" => "M14 17 Q18 5 30 13 Q42 5 46 17 L43 34 Q30 41 17 34 Z",
                    "MOLAR" => "M10 17 Q12 4 23 12 Q30 5 37 12 Q48 4 50 17 L46 35 Q30 42 14 35 Z",
                    _ => "M17 12 Q30 8 43 12 L41 33 Q30 39 19 33 Z" };
                using var roots = SKPath.ParseSvgPathData(tooth.Type == "MOLAR" ? "M17 31 Q12 61 20 76 L29 45 L39 76 Q48 61 43 31" : "M20 30 Q20 62 30 77 Q40 62 40 30");
                using var outline = SKPath.ParseSvgPathData(crown);
                canvas.DrawPath(roots, stroke); canvas.DrawPath(outline, stroke);
                canvas.DrawText(tooth.Fdi.ToString(), 20, 98, SKTextAlign.Left, font, ink);
                canvas.DrawText(tooth.Findings.Count == 0 ? "NR" : $"H:{tooth.Findings.Count}", 15, 120, SKTextAlign.Left, font, ink);
                canvas.Restore();
            }
        }
        using var image = SKImage.FromBitmap(bitmap); using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        var visual = section.AddImage("base64:" + Convert.ToBase64String(png.ToArray()));
        visual.Width = Unit.FromCentimeter(17); visual.LockAspectRatio = true;
        section.AddParagraph("NR: sin hallazgos registrados, no implica pieza sana. H:n: cantidad de hallazgos; consulte las superficies y observaciones en la tabla del examen. Superior permanente, superior temporal, inferior temporal e inferior permanente, según la dentición registrada.");
    }
}
