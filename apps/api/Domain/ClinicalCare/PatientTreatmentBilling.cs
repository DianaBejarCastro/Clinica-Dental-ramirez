namespace ClinicaRamirez.Api.Domain.ClinicalCare;

public sealed class PatientTreatmentBillingVersion : IClinicalImmutable
{
    public Guid? ClinicalEncounterId { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TreatmentPlanId { get; set; }
    public int Revision { get; set; }
    public Guid? PreviousVersionId { get; set; }
    public DateOnly? PlanDate { get; set; }
    public string? Diagnosis { get; set; }
    public bool? Extractions { get; set; }
    public string? Description { get; set; }
    public string? SignatureName { get; set; }
    public byte[]? SignatureImage { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public Guid UpdatedByUserId { get; set; }
    public List<PatientTreatmentInstallment> Installments { get; set; } = [];
}

public sealed class PatientTreatmentInstallment : IClinicalImmutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientTreatmentBillingVersionId { get; set; }
    public int Number { get; set; }
    public decimal Amount { get; set; }
    public DateOnly DueDate { get; set; }
}

public sealed class TreatmentPaymentSignature : IClinicalImmutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TreatmentPaymentId { get; set; }
    public string? SignatureName { get; set; }
    public byte[]? SignatureImage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
