namespace ClinicaRamirez.Api.DTOs.ClinicalCare;

public sealed record ClinicalHistoryDocumentEvent(string Action);
public sealed record ClinicalHistoryDocumentData(string ClinicName, string Contact, byte[]? Logo,
    string PatientName, Guid PatientId, DateTime GeneratedAt, IReadOnlyList<ClinicalHistoryDocumentSection> Sections)
{
    public IReadOnlyList<ClinicalDocumentChart> Charts { get; init; } = [];
    public IReadOnlyList<ClinicalTreatmentEpisode> Treatments { get; init; } = [];
    public IReadOnlyList<ClinicalCareAppointment> CareAppointments { get; init; } = [];
}
// Clinical projections deliberately exclude all prices, accounts and payments.
public sealed record ClinicalTreatmentEpisode(Guid Id, string Title, string Status, string Doctor,
    DateTime StartedAt, DateTime? CompletedAt, IReadOnlyList<ClinicalTreatmentPlan> Plans);
public sealed record ClinicalTreatmentPlan(Guid Id, string Title, string Status, DateTime CreatedAt,
    DateTime UpdatedAt, IReadOnlyList<ClinicalTreatmentProcedure> Procedures);
public sealed record ClinicalTreatmentProcedure(string Name, string? Description, int? ToothNumber,
    string? ToothSurface, int Quantity, string Status, DateTime UpdatedAt);
public sealed record ClinicalCareAppointment(Guid Id, string Date, string Time, Guid? EpisodeId);
public sealed record ClinicalDocumentChart(string Caption, IReadOnlyList<ClinicalDocumentTooth> Teeth);
public sealed record ClinicalDocumentTooth(int Fdi, int Quadrant, int Order, string Type, IReadOnlyList<string> Findings);
public sealed record ClinicalHistoryDocumentSection(string Title, IReadOnlyList<string> Lines);
