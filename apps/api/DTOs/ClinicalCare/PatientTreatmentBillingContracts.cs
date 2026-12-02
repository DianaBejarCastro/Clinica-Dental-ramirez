using System.ComponentModel.DataAnnotations;
namespace ClinicaRamirez.Api.DTOs.ClinicalCare;

public sealed record PatientTreatmentInstallmentInput(int Number, decimal Amount, DateOnly DueDate);
public sealed record PatientTreatmentBillingInput(int? ExpectedRevision, DateOnly? PlanDate,
    [MaxLength(2000)] string? Diagnosis, bool? Extractions, [MaxLength(8000)] string? Description,
    [MaxLength(200)] string? SignatureName, [MaxLength(175000)] string? SignatureImageData,
    [Required, MaxLength(240)] PatientTreatmentInstallmentInput[] Installments);
public sealed record PatientTreatmentBillingMetadata(Guid Id, int Revision, DateOnly? PlanDate, string? Diagnosis,
    bool? Extractions, string? Description, string? SignatureName, string? SignatureImageData,
    PatientTreatmentInstallmentInput[] Installments);
public sealed record PatientTreatmentPaymentInput(Guid IdempotencyKey, decimal Amount,
    [MaxLength(8000)] string? PaymentMethod, [MaxLength(8000)] string? Reference, [MaxLength(8000)] string? Notes,
    [MaxLength(200)] string? SignatureName, [MaxLength(175000)] string? SignatureImageData);
public sealed record PatientTreatmentPaymentDto(Guid Id, decimal Amount, decimal EffectiveAmount, DateTime PaidAt,
    string? PaymentMethod, string? Reference, string? SignatureName, string? SignatureImageData);
public sealed record PatientTreatmentInstallmentDto(int Number, decimal Amount, DateOnly DueDate, decimal PaidAmount,
    decimal CumulativePaid, Guid[] PaymentIds, string[] SignatureNames);
public sealed record PatientTreatmentFinance(Guid AccountId, decimal Total, decimal Paid, decimal Pending,
    string PaymentStatus, DateOnly? NextDueDate, PatientTreatmentInstallmentDto[] Installments,
    PatientTreatmentPaymentDto[] Payments);
public sealed record PatientTreatmentBillingPlan(Guid Id, string Title, string Status, Guid EpisodeId,
    string EpisodeTitle, Guid DoctorId, string DoctorName, string DoctorLicense, bool CanEdit, bool CanPay,
    PatientTreatmentBillingMetadata? Metadata, PatientTreatmentFinance? Finance);
public sealed record PatientTreatmentBillingContext(PatientTreatmentBillingPlan[] Plans);
public sealed record PatientTreatmentPaymentResult(PatientTreatmentBillingPlan Plan, PatientTreatmentPaymentDto Payment);
