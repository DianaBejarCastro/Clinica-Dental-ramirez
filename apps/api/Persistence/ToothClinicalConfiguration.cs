using ClinicaRamirez.Api.Domain.DentalCharting;
using ClinicaRamirez.Api.Domain.Identity;
using ClinicaRamirez.Api.Domain.ClinicAdministration;
using Microsoft.EntityFrameworkCore;
namespace ClinicaRamirez.Api.Persistence;

public static class ToothClinicalConfiguration
{
    public static void ConfigureToothClinical(this ModelBuilder b)
    {
        b.Entity<ToothChange>(e => {
            e.ToTable("OdontogramToothChanges", t => {
                t.HasCheckConstraint("CK_OdontogramToothChanges_Action", "\"Action\" IN ('CHANGED','REMOVED','NO_CHANGE')");
                t.HasCheckConstraint("CK_OdontogramToothChanges_Revision", "\"ExamRevision\" > 0");
            });
            e.HasKey(x => x.Id); e.Property(x => x.Action).HasMaxLength(12); e.Property(x => x.ExamStatus).HasMaxLength(9);
            e.HasIndex(x => new { x.OdontogramExamId, x.DentalToothId, x.ExamRevision }).IsUnique();
            e.HasIndex(x => new { x.DentalToothId, x.RecordedAt });
            e.HasOne<OdontogramExam>().WithMany().HasForeignKey(x => x.OdontogramExamId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<DentalTooth>().WithMany().HasForeignKey(x => x.DentalToothId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<DoctorProfile>().WithMany().HasForeignKey(x => x.RecordedByDoctorProfileId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.RecordedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Findings).WithOne().HasForeignKey(x => x.ToothChangeId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<ToothChangeFinding>(e => {
            e.ToTable("OdontogramToothChangeFindings", t => t.HasCheckConstraint("CK_ToothChangeFindings_State", "\"State\" IN ('BEFORE','AFTER')"));
            e.HasKey(x => x.Id); e.Property(x => x.State).HasMaxLength(6); e.Property(x => x.Observation).HasMaxLength(4000); e.Property(x => x.TreatmentStage).HasMaxLength(8); e.Property(x => x.Material).HasMaxLength(200); e.Property(x => x.ClinicalStatus).HasMaxLength(12);
            e.HasIndex(x => new { x.ToothChangeId, x.State, x.DisplayOrder }).IsUnique();
            e.HasOne<OdontogramFindingType>().WithMany().HasForeignKey(x => x.FindingTypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Surfaces).WithOne().HasForeignKey(x => x.ToothChangeFindingId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<ToothChangeSurface>(e => {
            e.ToTable("OdontogramToothChangeSurfaces"); e.HasKey(x => new { x.ToothChangeFindingId, x.DentalSurfaceId });
            e.HasOne<DentalSurface>().WithMany().HasForeignKey(x => x.DentalSurfaceId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
