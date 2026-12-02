namespace ClinicaRamirez.Api.Domain.Patients;

public sealed class PatientAdmission
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientProfileId { get; set; }
    public PatientProfile PatientProfile { get; set; } = null!;
    public string? CityOrOrigin { get; set; }
    public string? OfficeAddress { get; set; }
    public string? OfficePhone { get; set; }
    public string? MaritalStatus { get; set; }
    public string? Occupation { get; set; }
    public string? BirthPlace { get; set; }
    public string? FamilyHistory { get; set; }
    public bool? PregnancyStatus { get; set; }
    public bool? PreviousSurgery { get; set; }
    public bool? CurrentMedicalTreatment { get; set; }
    public bool? CurrentMedication { get; set; }
    public bool? UnusualAnesthesiaReaction { get; set; }
    public bool? PostInjuryBleeding { get; set; }
    public bool? DrugAllergy { get; set; }
    public bool? FrequentFainting { get; set; }
    public bool? SurgicalRisk { get; set; }
    public string? MedicalAlerts { get; set; }
    public string? ReferredBy { get; set; }
    public string? ConsultationReason { get; set; }
    public string? Landline { get; set; }
    public string? ContactEmail { get; set; }
    public string RecordIdentifier { get; set; } = null!;
    public Guid? AssignedDentistId { get; set; }
    public DateOnly? AdmissionDate { get; set; }
    public DateOnly? HistoricalFirstConsultationDate { get; set; }
    public string? ReferralKind { get; set; }
    public Guid? ReferredByDoctorId { get; set; }
    public string Status { get; set; } = "DRAFT";
    public bool Draft { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public Guid UpdatedByUserId { get; set; }
}
