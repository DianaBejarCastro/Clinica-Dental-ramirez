using System.ComponentModel.DataAnnotations;
namespace ClinicaRamirez.Api.DTOs.ClinicalCare;

public sealed record OrthodonticDentalWidthInput(int FdiCode, decimal WidthMm);
public sealed record OrthodonticDentalArchInput([Required, MaxLength(5)] string Arch, decimal? AvailableSpaceMm, [MaxLength(20)] string? Diagnosis);
public sealed record OrthodonticDentalArchResponse(string Arch, decimal? AvailableSpaceMm, string? Diagnosis, decimal? RequiredSpaceMm, decimal? DiscrepancyMm);
public sealed record OrthodonticDentalRadiographInput([Required, MaxLength(10)] string Kind, Guid RadiographId);
public sealed record OrthodonticDentalReferralInput([Required, MaxLength(20)] string Code, [MaxLength(2000)] string? Details);
public sealed record OrthodonticDentalSaveInput(
    int? ExpectedRevision,
    [Required, MaxLength(24)] OrthodonticDentalWidthInput[] ToothWidths,
    [Required, MaxLength(2)] OrthodonticDentalArchInput[] Arches,
    [MaxLength(12)] string? BoltonAnteriorDiagnosis, [MaxLength(12)] string? BoltonTotalDiagnosis,
    [MaxLength(10)] string? UpperArchShape, [MaxLength(10)] string? LowerArchShape,
    [MaxLength(10)] string? ArchHeight, [MaxLength(12)] string? ArchWidth,
    decimal? OverbiteMm, decimal? OverjetMm,
    [MaxLength(20)] string? DentalAlignment, [MaxLength(9)] string? AngleClass, [MaxLength(5)] string? AngleDivision,
    [MaxLength(11)] string? SpeeCurve, bool? PosteriorCrossbite,
    [MaxLength(10)] string? CrossbiteType, bool? CrossbiteLeft, bool? CrossbiteRight,
    decimal? IntermolarDistanceMm, decimal? IntercanineDistanceMm,
    [MaxLength(8000)] string? RadiographicFindings,
    [Required, MaxLength(50)] OrthodonticDentalRadiographInput[] Radiographs,
    [Required, MaxLength(8)] OrthodonticDentalReferralInput[] Referrals);
public sealed record OrthodonticDentalRecord(
    Guid Id, int Revision, DateTime UpdatedAt, Guid UpdatedByUserId,
    OrthodonticDentalWidthInput[] ToothWidths, OrthodonticDentalArchResponse[] Arches,
    string? BoltonAnteriorDiagnosis, string? BoltonTotalDiagnosis, string? UpperArchShape, string? LowerArchShape,
    string? ArchHeight, string? ArchWidth, decimal? OverbiteMm, decimal? OverjetMm,
    string? DentalAlignment, string? AngleClass, string? AngleDivision, string? SpeeCurve,
    bool? PosteriorCrossbite, string? CrossbiteType, bool? CrossbiteLeft, bool? CrossbiteRight,
    decimal? IntermolarDistanceMm, decimal? IntercanineDistanceMm, string? RadiographicFindings,
    OrthodonticDentalRadiographInput[] Radiographs, OrthodonticDentalReferralInput[] Referrals,
    decimal? BoltonAnteriorPercent, decimal? BoltonTotalPercent);
public sealed record OrthodonticDentalContext(OrthodonticDentalRecord? Record);
