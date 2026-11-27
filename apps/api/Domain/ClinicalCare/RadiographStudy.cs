namespace ClinicaRamirez.Api.Domain.ClinicalCare;
public sealed class RadiographStudy : IClinicalRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClinicId { get; set; }
    public Guid PatientProfileId { get; set; }
    public Guid UploadedByUserId { get; set; }
    public Guid? ClinicalEncounterId { get; set; }
    public int? DentalToothId { get; set; }
    public string StudyType { get; set; } = "OTHER";
    public DateOnly AcquiredOn { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public string? Region { get; set; }
    public string? Notes { get; set; }
    public string? Findings { get; set; }
    public string Status { get; set; } = "PENDING";
    public List<RadiographFile> Files { get; set; } = [];
}
public sealed class RadiographFile : IClinicalImmutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyId { get; set; }
    public RadiographStudy Study { get; set; } = null!;
    public string ObjectKey { get; set; } = "";
    public string FileName { get; set; } = "";
    public string MimeType { get; set; } = "";
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = "";
    public int Width { get; set; }
    public int Height { get; set; }
}
