using ClinicaRamirez.Api.Domain.ClinicalCare;
namespace ClinicaRamirez.Api.Domain.DentalCharting;

// Audit snapshots only. OdontogramExam/Findings remain the current clinical source.
public sealed class ToothChange : IClinicalImmutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OdontogramExamId { get; set; }
    public int DentalToothId { get; set; }
    public int ExamRevision { get; set; }
    public Guid RecordedByDoctorProfileId { get; set; }
    public Guid RecordedByUserId { get; set; }
    public DateTime RecordedAt { get; set; }
    public string Action { get; set; } = "";
    public string ExamStatus { get; set; } = "DRAFT";
    public List<ToothChangeFinding> Findings { get; set; } = [];
}
public sealed class ToothChangeFinding : IClinicalImmutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ToothChangeId { get; set; }
    public string State { get; set; } = "AFTER";
    public int DisplayOrder { get; set; }
    public int FindingTypeId { get; set; }
    public string? Observation { get; set; }
    public string? TreatmentStage { get; set; }
    public string? Material { get; set; }
    public string? ClinicalStatus { get; set; }
    public List<ToothChangeSurface> Surfaces { get; set; } = [];
}
public sealed class ToothChangeSurface : IClinicalImmutable
{
    public Guid ToothChangeFindingId { get; set; }
    public int DentalSurfaceId { get; set; }
}
