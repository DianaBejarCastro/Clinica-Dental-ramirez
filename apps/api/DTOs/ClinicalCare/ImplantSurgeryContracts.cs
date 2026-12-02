using System.ComponentModel.DataAnnotations;

namespace ClinicaRamirez.Api.DTOs.ClinicalCare;

public sealed record ImplantSurgeryTeamInput(
    [Required, MaxLength(20)] string Role, Guid? DoctorId, [MaxLength(200)] string Name);
public sealed record ImplantSurgerySignatureInput(
    [Required, MaxLength(20)] string Role, [Required, MaxLength(200)] string SignedName,
    [MaxLength(175000)] string? ImageData);
public sealed record ImplantSurgeryFollowUpInput(
    DateOnly Date, [Required, MaxLength(2000)] string Procedure, Guid? ResponsibleDoctorId,
    [MaxLength(200)] string ResponsibleName);
public sealed record ImplantSurgerySaveInput(
    int? ExpectedRevision,
    [MaxLength(8000)] string? ConsultationReason, [MaxLength(8000)] string? SurgicalPlan,
    [MaxLength(8000)] string? ProstheticPlan, [MaxLength(200)] string? SurgeryType,
    [MaxLength(8000)] string? SurgeryDescription,
    DateOnly? AuthorizationDate, DateOnly? SurgeryDate, DateOnly? ConsentDate,
    bool? ConsentAccepted, bool? RecordsUseAccepted, bool? AdditionalProceduresAccepted,
    [Required, MaxLength(5)] ImplantSurgeryTeamInput[] Team,
    [Required, MaxLength(3)] ImplantSurgerySignatureInput[] Signatures,
    [Required, MaxLength(100)] ImplantSurgeryFollowUpInput[] FollowUps);
public sealed record ImplantSurgeryRecord(
    Guid Id, int Revision, DateTime UpdatedAt, Guid UpdatedByUserId,
    string? ConsultationReason, string? SurgicalPlan, string? ProstheticPlan,
    string? SurgeryType, string? SurgeryDescription,
    DateOnly? AuthorizationDate, DateOnly? SurgeryDate, DateOnly? ConsentDate,
    bool? ConsentAccepted, bool? RecordsUseAccepted, bool? AdditionalProceduresAccepted,
    ImplantSurgeryTeamInput[] Team, ImplantSurgerySignatureInput[] Signatures,
    ImplantSurgeryFollowUpInput[] FollowUps, string ConsentTextVersion);
public sealed record ImplantSurgeryContext(ImplantSurgeryRecord? Record, AdmissionDoctorOption[] Doctors);
