using ClinicaRamirez.Api.DTOs.ClinicalCare;
using MigraDoc.DocumentObjectModel;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

internal static class ClinicalDocumentLayout
{
    public static void Entries(Section section, ClinicalHistoryDocumentSection part)
    {
        section.AddParagraph(part.Title, StyleNames.Heading1);
        if (part.Lines.Count == 0) { section.AddParagraph("No registrado."); return; }
        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(.35);
        table.Borders.Color = Color.Parse("#CAD4D6");
        table.AddColumn(Unit.FromCentimeter(1));
        table.AddColumn(Unit.FromCentimeter(16));
        var heading = table.AddRow(); heading.HeadingFormat = true;
        heading.Shading.Color = Color.Parse("#F1F6F6");
        heading.Cells[0].AddParagraph("N.º"); heading.Cells[1].AddParagraph("Registro clínico · datos, fecha y responsable");
        var index = 0;
        foreach (var entry in part.Lines)
        {
            // Bound row size: long narratives continue in separate rows rather than clipping a page.
            foreach (var fragment in Split(entry))
            {
                var row = table.AddRow();
                row.TopPadding = row.BottomPadding = Unit.FromPoint(5);
                row.Cells[0].AddParagraph((++index).ToString(System.Globalization.CultureInfo.InvariantCulture));
                row.Cells[1].AddParagraph(fragment);
            }
        }
    }
    private static IEnumerable<string> Split(string text)
    {
        foreach (var line in text.Split('\n'))
        {
            if (line.Length == 0) continue;
            for (var start = 0; start < line.Length;)
            {
                var length = Math.Min(700, line.Length - start);
                if (start + length < line.Length) {
                    var space = line.LastIndexOf(' ', start + length - 1, length);
                    if (space > start) length = space - start + 1;
                    else if (char.IsHighSurrogate(line[start + length - 1])) length--;
                }
                yield return line.Substring(start, length); start += length;
            }
        }
    }
}
