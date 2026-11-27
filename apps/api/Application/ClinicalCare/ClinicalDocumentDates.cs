using System.Globalization;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

// Instants remain UTC in storage; date-only clinical fields must not use this formatter.
public static class ClinicalDocumentDates
{
    private static readonly TimeZoneInfo ClinicZone = TimeZoneInfo.FindSystemTimeZoneById("America/La_Paz");
    public static string Format(DateTime? instant) => instant is null ? "No registrado" :
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(instant.Value, DateTimeKind.Utc), ClinicZone)
            .ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) + " (hora Bolivia)";
}
