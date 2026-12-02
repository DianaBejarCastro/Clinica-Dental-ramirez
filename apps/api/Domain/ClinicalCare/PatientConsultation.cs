namespace ClinicaRamirez.Api.Domain.ClinicalCare;

public sealed class PatientConsultation : IClinicalRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientProfileId { get; set; }
    public Guid DoctorProfileId { get; set; }
    public Guid CenterId { get; set; }
    public Guid? SpecialtyId { get; set; }
    public string ConsultationType { get; set; } = "INITIAL";
    public string Reason { get; set; } = "";
    public DateTime ClinicalAt { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }
    public string Status { get; set; } = "OPEN";
    public long Revision { get; set; }
    public Guid? ActiveEncounterId { get; set; }
    public Guid IdempotencyKey { get; set; }
}

public sealed class PatientConsultationProfileChange : IClinicalImmutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClinicalEncounterId { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    public Guid RecordedByUserId { get; set; }
    public string SnapshotJson { get; set; } = "{}";
}
