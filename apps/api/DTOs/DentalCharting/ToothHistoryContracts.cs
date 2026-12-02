using System.ComponentModel.DataAnnotations;
namespace ClinicaRamirez.Api.DTOs.DentalCharting;

public sealed record ToothFindingInput(int FindingTypeId, [Required, MaxLength(5)] int[] SurfaceIds, [MaxLength(4000)] string? Observation, string? TreatmentStage = null, [MaxLength(200)] string? Material = null, string? ClinicalStatus = null);
public sealed record ToothSaveInput(Guid? ExpectedExamId, int? ExpectedRevision, [Required] string DentitionMode,
    [Required, MaxLength(312)] ToothFindingInput[] Findings);
public sealed record ToothClinicalContext(int ToothId, int FdiCode, OdontogramDetail? Detail, bool CanRecord, string? ReadOnlyReason);
public sealed record ToothHistoryItem(Guid Id, DateTime RecordedAt, DateTime ClinicalDate, string DoctorName, Guid DoctorId,
    string Action, string Source, Guid ExamId, string ExamStatus, FindingDto[] Findings, FindingDto[] BeforeFindings);
public sealed record ToothHistoryPage(ToothHistoryItem[] Items, int Total, int Page, int PageSize);

public sealed record ToothBatchItem(int ToothId, [Required, MaxLength(312)] ToothFindingInput[] Findings);
public sealed record ToothBatchSaveInput(Guid? ExpectedExamId, int? ExpectedRevision, [Required] string DentitionMode, [Required, MinLength(1), MaxLength(52)] ToothBatchItem[] Teeth);
