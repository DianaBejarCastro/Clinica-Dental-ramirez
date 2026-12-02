using ClinicaRamirez.Api.Domain.ClinicAdministration;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.Identity;
using ClinicaRamirez.Api.Domain.Patients;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Persistence;

public static class PatientConsultationConfiguration
{
    public static void ConfigurePatientConsultations(this ModelBuilder b)
    {
        b.Entity<PatientConsultation>(e => {
            e.ToTable("PatientConsultations", t => {
                t.HasCheckConstraint("CK_PatientConsultations_Type", "\"ConsultationType\" IN ('INITIAL','CONTROL','URGENCY','PROCEDURE')");
                t.HasCheckConstraint("CK_PatientConsultations_State", "length(btrim(\"Reason\")) > 0 AND \"Revision\" >= 0 AND ((\"Status\" = 'OPEN' AND \"EndedAt\" IS NULL) OR (\"Status\" = 'COMPLETED' AND \"EndedAt\" >= \"StartedAt\"))");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.ConsultationType).HasMaxLength(12);
            e.Property(x => x.Reason).HasMaxLength(8000);
            e.Property(x => x.Status).HasMaxLength(12);
            e.Property(x => x.Revision).IsConcurrencyToken();
            e.HasIndex(x => new { x.DoctorProfileId, x.IdempotencyKey }).IsUnique();
            e.HasIndex(x => new { x.DoctorProfileId, x.PatientProfileId }).IsUnique().HasFilter("\"Status\" = 'OPEN'");
            e.HasIndex(x => new { x.PatientProfileId, x.ClinicalAt });
            e.HasOne<PatientProfile>().WithMany().HasForeignKey(x => x.PatientProfileId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<DoctorProfile>().WithMany().HasForeignKey(x => x.DoctorProfileId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Center>().WithMany().HasForeignKey(x => x.CenterId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Specialty>().WithMany().HasForeignKey(x => x.SpecialtyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ClinicalEncounter>().WithMany().HasForeignKey(x => x.ActiveEncounterId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<ClinicalEncounter>(e => {
            e.HasOne<PatientConsultation>().WithMany().HasForeignKey(x => x.PatientConsultationId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.PatientConsultationId, x.TreatmentEpisodeId }).IsUnique();
            e.ToTable("ClinicalEncounters", t => t.HasCheckConstraint("CK_ClinicalEncounters_Source", "(\"AppointmentId\" IS NOT NULL AND \"PatientConsultationId\" IS NULL) OR (\"AppointmentId\" IS NULL AND \"PatientConsultationId\" IS NOT NULL)"));
        });
        b.Entity<TreatmentEpisode>().Property(x => x.Description).HasMaxLength(8000);
        b.Entity<ImplantSurgeryVersion>().HasOne<ClinicalEncounter>().WithMany().HasForeignKey(x => x.ClinicalEncounterId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<OrthodonticVersion>().HasOne<ClinicalEncounter>().WithMany().HasForeignKey(x => x.ClinicalEncounterId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<OrthodonticDentalVersion>().HasOne<ClinicalEncounter>().WithMany().HasForeignKey(x => x.ClinicalEncounterId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PatientTreatmentBillingVersion>().HasOne<ClinicalEncounter>().WithMany().HasForeignKey(x => x.ClinicalEncounterId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PatientConsultationProfileChange>(e => {
            e.ToTable("PatientConsultationProfileChanges"); e.HasKey(x => x.Id);
            e.Property(x => x.SnapshotJson).HasColumnType("jsonb");
            e.HasIndex(x => new { x.ClinicalEncounterId, x.RecordedAt });
            e.HasOne<ClinicalEncounter>().WithMany().HasForeignKey(x => x.ClinicalEncounterId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.RecordedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
