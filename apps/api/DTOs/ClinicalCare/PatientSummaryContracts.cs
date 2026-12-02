namespace ClinicaRamirez.Api.DTOs.ClinicalCare;

public sealed record PatientSummary(
    int ConsultationCount,
    int? ActiveTreatmentCount,
    bool CanViewTreatments,
    PatientSummaryConsultation[] Consultations,
    PatientSummaryTreatment[] Treatments);

public sealed record PatientSummaryConsultation(
    Guid Id,
    Guid? AppointmentId,
    DateTime ClinicalDate,
    string Title,
    string? Reason,
    string DoctorName,
    int OdontogramCount,
    int RadiographCount,
    int NoteCount,
    int? ProcedureCount);

public sealed record PatientSummaryTreatment(
    Guid Id,
    string Title,
    string Status,
    int CompletedItems,
    int TotalItems,
    int? ProgressPercent);
