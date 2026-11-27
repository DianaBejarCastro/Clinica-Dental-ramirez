using System.ComponentModel.DataAnnotations;
namespace ClinicaRamirez.Api.DTOs.ClinicalCare;
public sealed class RadiographUploadRequest
{
    [Required] public string StudyType { get; set; } = "";
    public DateOnly AcquiredOn { get; set; }
    [MaxLength(200)] public string? Region { get; set; }
    [MaxLength(4000)] public string? Notes { get; set; }
    [MaxLength(4000)] public string? Findings { get; set; }
    public Guid? ClinicalEncounterId { get; set; }
    public int? DentalToothId { get; set; }
    [Required] public List<IFormFile> Files { get; set; } = [];
}
public sealed record RadiographFileResponse(Guid Id, string FileName, string MimeType, long SizeBytes, int Width, int Height);
public sealed record RadiographResponse(Guid Id, string StudyType, DateOnly AcquiredOn, string? Region, int? DentalToothId,
    string? Notes, string? Findings, Guid? ClinicalEncounterId, DateTime UploadedAt, string UploadedBy, RadiographFileResponse[] Files);
public sealed record RadiographPage(RadiographResponse[] Items, int Total, int Page, int PageSize, bool StorageAvailable);
