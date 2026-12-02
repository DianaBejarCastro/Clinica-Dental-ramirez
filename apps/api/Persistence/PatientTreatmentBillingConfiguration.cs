using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.Identity;
using Microsoft.EntityFrameworkCore;
namespace ClinicaRamirez.Api.Persistence;

public static class PatientTreatmentBillingConfiguration
{
    public static void ConfigurePatientTreatmentBilling(this ModelBuilder b)
    {
        b.Entity<PatientTreatmentBillingVersion>(e => {
            e.ToTable("PatientTreatmentBillingVersions", t => {
                t.HasCheckConstraint("CK_PatientTreatmentBillingVersions_Revision", "\"Revision\" > 0");
                t.HasCheckConstraint("CK_PatientTreatmentBillingVersions_Signature", "\"SignatureImage\" IS NULL OR (octet_length(\"SignatureImage\") <= 131072 AND \"SignatureName\" IS NOT NULL AND length(btrim(\"SignatureName\")) > 0)");
            });
            e.HasKey(x => x.Id); e.HasIndex(x => new { x.TreatmentPlanId, x.Revision }).IsUnique();
            e.HasOne<TreatmentPlan>().WithMany().HasForeignKey(x => x.TreatmentPlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PatientTreatmentBillingVersion>().WithMany().HasForeignKey(x => new { x.TreatmentPlanId, x.PreviousVersionId })
                .HasPrincipalKey(x => new { x.TreatmentPlanId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Diagnosis).HasMaxLength(2000); e.Property(x => x.Description).HasMaxLength(8000);
            e.Property(x => x.SignatureName).HasMaxLength(200);
            e.HasMany(x => x.Installments).WithOne().HasForeignKey(x => x.PatientTreatmentBillingVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<PatientTreatmentInstallment>(e => {
            e.ToTable("PatientTreatmentInstallments", t => {
                t.HasCheckConstraint("CK_PatientTreatmentInstallments_Amount", "\"Amount\" > 0");
                t.HasCheckConstraint("CK_PatientTreatmentInstallments_Number", "\"Number\" BETWEEN 1 AND 240");
            });
            e.HasKey(x => x.Id); e.Property(x => x.Amount).HasPrecision(12, 2);
            e.HasIndex(x => new { x.PatientTreatmentBillingVersionId, x.Number }).IsUnique();
        });
        b.Entity<TreatmentPaymentSignature>(e => {
            e.ToTable("TreatmentPaymentSignatures", t => t.HasCheckConstraint("CK_TreatmentPaymentSignatures_Image", "\"SignatureImage\" IS NULL OR (octet_length(\"SignatureImage\") <= 131072 AND \"SignatureName\" IS NOT NULL AND length(btrim(\"SignatureName\")) > 0)"));
            e.HasKey(x => x.Id); e.HasIndex(x => x.TreatmentPaymentId).IsUnique();
            e.Property(x => x.SignatureName).HasMaxLength(200);
            e.HasOne<TreatmentPayment>().WithMany().HasForeignKey(x => x.TreatmentPaymentId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
