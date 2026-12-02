using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.Patients;
using ClinicaRamirez.Api.Domain.Identity;
using ClinicaRamirez.Api.Domain.ClinicAdministration;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Persistence;

public static class ImplantSurgeryConfiguration
{
    public static void ConfigureImplantSurgery(this ModelBuilder b)
    {
        b.Entity<ImplantSurgeryPlan>(e => {
            e.ToTable("ImplantSurgeryPlans"); e.HasKey(x => x.Id);
            e.HasIndex(x => x.PatientProfileId).IsUnique();
            e.HasOne<PatientProfile>().WithMany().HasForeignKey(x => x.PatientProfileId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<ImplantSurgeryVersion>(e => {
            e.ToTable("ImplantSurgeryVersions", t => t.HasCheckConstraint("CK_ImplantSurgeryVersions_Revision", "\"Revision\" > 0"));
            e.HasKey(x => x.Id); e.HasIndex(x => new { x.ImplantSurgeryPlanId, x.Revision }).IsUnique();
            e.HasOne<ImplantSurgeryPlan>().WithMany().HasForeignKey(x => x.ImplantSurgeryPlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ImplantSurgeryVersion>().WithMany().HasForeignKey(x => x.PreviousVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.ConsultationReason).HasMaxLength(8000); e.Property(x => x.SurgicalPlan).HasMaxLength(8000);
            e.Property(x => x.ProstheticPlan).HasMaxLength(8000); e.Property(x => x.SurgeryType).HasMaxLength(200);
            e.Property(x => x.SurgeryDescription).HasMaxLength(8000); e.Property(x => x.ConsentTextVersion).HasMaxLength(40);
            e.HasMany(x => x.Team).WithOne().HasForeignKey(x => x.ImplantSurgeryVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Signatures).WithOne().HasForeignKey(x => x.ImplantSurgeryVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.FollowUps).WithOne().HasForeignKey(x => x.ImplantSurgeryVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<ImplantSurgeryTeamMember>(e => {
            e.ToTable("ImplantSurgeryTeamMembers", t => t.HasCheckConstraint("CK_ImplantSurgeryTeamMembers_Role", "\"Role\" IN ('LEAD_SURGEON','SECOND_SURGEON','ASSISTANT','CIRCULATING','APPROVER') AND length(btrim(\"Name\")) > 0"));
            e.HasKey(x => x.Id); e.HasIndex(x => new { x.ImplantSurgeryVersionId, x.Role }).IsUnique();
            e.Property(x => x.Role).HasMaxLength(20); e.Property(x => x.Name).HasMaxLength(200);
            e.HasOne<DoctorProfile>().WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<ImplantSurgerySignature>(e => {
            e.ToTable("ImplantSurgerySignatures", t => t.HasCheckConstraint("CK_ImplantSurgerySignatures_Role", "\"Role\" IN ('PATIENT','PROFESSIONAL','APPROVER') AND length(btrim(\"SignedName\")) > 0 AND (\"Image\" IS NULL OR octet_length(\"Image\") <= 131072)"));
            e.HasKey(x => x.Id); e.HasIndex(x => new { x.ImplantSurgeryVersionId, x.Role }).IsUnique();
            e.Property(x => x.Role).HasMaxLength(20); e.Property(x => x.SignedName).HasMaxLength(200);
        });
        b.Entity<ImplantSurgeryFollowUp>(e => {
            e.ToTable("ImplantSurgeryFollowUps", t => t.HasCheckConstraint("CK_ImplantSurgeryFollowUps_Domain", "length(btrim(\"Procedure\")) > 0 AND length(btrim(\"ResponsibleName\")) > 0 AND \"DisplayOrder\" >= 0"));
            e.HasKey(x => x.Id); e.HasIndex(x => new { x.ImplantSurgeryVersionId, x.DisplayOrder }).IsUnique();
            e.Property(x => x.Procedure).HasMaxLength(2000); e.Property(x => x.ResponsibleName).HasMaxLength(200);
            e.HasOne<DoctorProfile>().WithMany().HasForeignKey(x => x.ResponsibleDoctorId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
