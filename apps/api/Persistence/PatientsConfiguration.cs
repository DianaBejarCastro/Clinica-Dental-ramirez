using ClinicaRamirez.Api.Domain.Patients;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Persistence;

public static class PatientsConfiguration
{
    public static void ConfigurePatients(this ModelBuilder b)
    {
        b.HasSequence<long>("PatientRecordNumberSequence");
        b.Entity<PatientProfile>(e => {
            e.HasKey(x => x.Id);
            e.HasOne(x => x.User).WithOne().HasForeignKey<PatientProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.EmergencyContactName).HasMaxLength(200).IsRequired();
            e.Property(x => x.EmergencyContactPhone).HasMaxLength(30).IsRequired();
            e.Property(x => x.BloodType).HasMaxLength(10).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(4000);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasIndex(x => x.IsActive);
            e.ToTable("PatientProfiles", t => {
                t.HasCheckConstraint("CK_PatientProfiles_RequiredContact", "length(btrim(\"EmergencyContactPhone\")) >= 0");
                t.HasCheckConstraint("CK_PatientProfiles_BloodType", "\"BloodType\" IN ('','A+','A-','B+','B-','AB+','AB-','O+','O-','UNKNOWN')");
            });
        });

        b.Entity<PatientAdmission>(e => {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.PatientProfileId).IsUnique();
            e.HasOne(x => x.PatientProfile).WithOne(x => x.Admission).HasForeignKey<PatientAdmission>(x => x.PatientProfileId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.CityOrOrigin).HasMaxLength(200);
            e.Property(x => x.OfficeAddress).HasMaxLength(500);
            e.Property(x => x.OfficePhone).HasMaxLength(30);
            e.Property(x => x.MaritalStatus).HasMaxLength(100);
            e.Property(x => x.Occupation).HasMaxLength(200);
            e.Property(x => x.BirthPlace).HasMaxLength(200);
            e.Property(x => x.FamilyHistory).HasMaxLength(8000);
            e.Property(x => x.MedicalAlerts).HasMaxLength(8000);
            e.Property(x => x.ReferredBy).HasMaxLength(500);
            e.Property(x => x.ConsultationReason).HasMaxLength(8000);
            e.Property(x => x.Landline).HasMaxLength(30);
            e.Property(x => x.ContactEmail).HasMaxLength(254);
            e.Property(x => x.RecordIdentifier).HasMaxLength(100).IsRequired()
                .HasDefaultValueSql("'HC-' || nextval('\"PatientRecordNumberSequence\"')::text");
            e.HasIndex(x => x.RecordIdentifier).IsUnique();
            e.Property(x => x.ReferralKind).HasMaxLength(12);
            e.HasOne<ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile>().WithMany()
                .HasForeignKey(x => x.AssignedDentistId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile>().WithMany()
                .HasForeignKey(x => x.ReferredByDoctorId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Status).HasMaxLength(8).IsRequired();
            e.Property(x => x.UpdatedByUserId).IsRequired();
            e.HasOne<ClinicaRamirez.Api.Domain.Identity.User>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable("PatientAdmissions", t => {
                t.HasCheckConstraint("CK_PatientAdmissions_Status", "\"Status\" IN ('DRAFT','COMPLETE') AND \"Draft\" = (\"Status\" = 'DRAFT')");
                t.HasCheckConstraint("CK_PatientAdmissions_Completed", "(\"Status\" = 'COMPLETE' AND \"CompletedAt\" IS NOT NULL) OR (\"Status\" = 'DRAFT' AND \"CompletedAt\" IS NULL)");
                t.HasCheckConstraint("CK_PatientAdmissions_RecordIdentifier", "length(btrim(\"RecordIdentifier\")) > 0");
            });
        });
    }
}
