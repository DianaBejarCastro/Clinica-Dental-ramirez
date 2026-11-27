using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.ClinicAdministration;
using ClinicaRamirez.Api.Domain.DentalCharting;
using ClinicaRamirez.Api.Domain.Identity;
using ClinicaRamirez.Api.Domain.Patients;
using Microsoft.EntityFrameworkCore;
namespace ClinicaRamirez.Api.Persistence;
public static class RadiographConfiguration
{
    public static void ConfigureRadiographs(this ModelBuilder b)
    {
        b.Entity<RadiographStudy>(e => {
            e.ToTable("RadiographStudies", t => {
                t.HasCheckConstraint("CK_RadiographStudies_Status", "\"Status\" IN ('PENDING','READY','CLEANED')");
                t.HasCheckConstraint("CK_RadiographStudies_Type", "\"StudyType\" IN ('PERIAPICAL','BITEWING','OCCLUSAL','PANORAMIC','CEPHALOMETRIC','CBCT','OTHER')");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasMaxLength(12);
            e.Property(x => x.StudyType).HasMaxLength(20);
            e.Property(x => x.Region).HasMaxLength(200);
            e.Property(x => x.Notes).HasMaxLength(4000);
            e.Property(x => x.Findings).HasMaxLength(4000);
            e.HasOne<Clinic>().WithMany().HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PatientProfile>().WithMany().HasForeignKey(x => x.PatientProfileId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UploadedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ClinicalEncounter>().WithMany().HasForeignKey(x => x.ClinicalEncounterId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<DentalTooth>().WithMany().HasForeignKey(x => x.DentalToothId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.PatientProfileId, x.Status, x.AcquiredOn });
            e.HasIndex(x => new { x.Status, x.UploadedAt });
        });
        b.Entity<RadiographFile>(e => {
            e.ToTable("RadiographFiles", t => t.HasCheckConstraint("CK_RadiographFiles_Size", "\"SizeBytes\" > 0 AND \"SizeBytes\" <= 20971520 AND \"Width\" > 0 AND \"Height\" > 0"));
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Study).WithMany(x => x.Files).HasForeignKey(x => x.StudyId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.ObjectKey).HasMaxLength(128);
            e.Property(x => x.FileName).HasMaxLength(255);
            e.Property(x => x.MimeType).HasMaxLength(32);
            e.Property(x => x.Sha256).HasMaxLength(64);
            e.HasIndex(x => x.ObjectKey).IsUnique();
        });
    }
}
