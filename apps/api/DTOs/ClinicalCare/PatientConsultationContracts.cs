using System.ComponentModel.DataAnnotations;

namespace ClinicaRamirez.Api.DTOs.ClinicalCare;

public sealed record ConsultationOption(Guid Id, string Name);
public sealed record ConsultationEpisodeOption(Guid Id, string Title, string? Description);
public sealed record PatientConsultationOptions(ConsultationOption Doctor, ConsultationOption[] Centers,
    ConsultationOption[] Specialties, ConsultationEpisodeOption[] Episodes, PatientConsultationContext? ActiveSession);
public sealed record ConsultationTreatmentInput(Guid? EpisodeId, [MaxLength(200)] string? Title, [MaxLength(8000)] string? Description);
public sealed record PatientConsultationCreateInput(Guid CenterId, Guid? SpecialtyId, [Required, MaxLength(12)] string ConsultationType,
    [Required, MaxLength(8000)] string Reason, DateOnly ClinicalDate, TimeOnly ClinicalTime,
    [Required, MinLength(1), MaxLength(20)] ConsultationTreatmentInput[] Treatments, int ActiveTreatmentIndex, Guid IdempotencyKey);
public sealed record ConsultationAddTreatmentInput(Guid? EpisodeId, [MaxLength(200)] string? Title, [MaxLength(8000)] string? Description, long ExpectedRevision);
public sealed record ConsultationSelectTreatmentInput(Guid EncounterId, long ExpectedRevision);
public sealed record ConsultationRevisionInput(long ExpectedRevision);
public sealed record ConsultationSoapInput(Guid EncounterId, long ExpectedRevision, [MaxLength(8000)] string Subjective,
    [MaxLength(8000)] string Objective, [MaxLength(8000)] string Assessment, [MaxLength(8000)] string Plan, long Revision, bool Sign = false);
public sealed record ConsultationAddendumInput(Guid EncounterId, long ExpectedRevision, [Required, MaxLength(8000)] string Reason,
    [Required, MaxLength(8000)] string Content);
public sealed record ConsultationTreatmentDto(Guid EncounterId, Guid EpisodeId, string Title, string Status, string? Description);
public sealed record PatientConsultationContext(Guid Id, Guid PatientId, Guid DoctorId, string DoctorName, Guid CenterId, string CenterName,
    Guid? SpecialtyId, string? SpecialtyName, string ConsultationType, string Reason, DateTime ClinicalAt, DateTime StartedAt,
    DateTime? EndedAt, string Status, long Revision, Guid? ActiveEncounterId, ConsultationTreatmentDto[] Treatments, SoapDto? ActiveSoap);
