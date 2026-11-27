using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.DTOs.ClinicalCare;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

public static class ClinicalDocumentForms
{
    public static ClinicalHistoryDocumentData Select(ClinicalHistoryDocumentData data, string form)
    {
        var prefix = form switch {
            "complete" => null, "medical" => "02", "odontogram" => "05",
            "periodontal" => "06", "treatment" => "07", "progress" => "04",
            "radiographs" => "08", _ => throw new ApiException(400, "Documento no válido.")
        };
        if (prefix is null) return data;
        var selected = data.Sections.Where(x => x.Title.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
        if (!selected.Any(x => x.Lines.Count > 0)) throw new ApiException(404, "No hay registros para este documento.");
        return data with { Charts = form == "odontogram" ? data.Charts : [], Sections = data.Sections.Where(x => x.Title.StartsWith("01", StringComparison.Ordinal)).Concat(selected).ToArray() };
    }
}
