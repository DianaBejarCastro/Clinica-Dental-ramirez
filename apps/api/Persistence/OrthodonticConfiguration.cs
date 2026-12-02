using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.Patients;
using ClinicaRamirez.Api.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Persistence;

public static class OrthodonticConfiguration
{
    public static void ConfigureOrthodontics(this ModelBuilder b)
    {
        b.Entity<OrthodonticPlan>(e => {
            e.ToTable("OrthodonticPlans"); e.HasKey(x => x.Id);
            e.HasIndex(x => x.PatientProfileId).IsUnique();
            e.HasOne<PatientProfile>().WithMany().HasForeignKey(x => x.PatientProfileId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<OrthodonticVersion>(e => {
            e.ToTable("OrthodonticVersions", t => {
                t.HasCheckConstraint("CK_OrthodonticVersions_Revision", "\"Revision\" > 0");
                t.HasCheckConstraint("CK_OrthodonticVersions_Dates", "\"StartDate\" IS NULL OR \"EndDate\" IS NULL OR \"EndDate\" >= \"StartDate\"");
                t.HasCheckConstraint("CK_OrthodonticVersions_Measures", "(\"HeightM\" IS NULL OR \"HeightM\" BETWEEN 0.3 AND 2.5) AND (\"WeightKg\" IS NULL OR \"WeightKg\" BETWEEN 1 AND 400) AND (\"BrothersCount\" IS NULL OR \"BrothersCount\" BETWEEN 0 AND 50) AND (\"SistersCount\" IS NULL OR \"SistersCount\" BETWEEN 0 AND 50) AND (\"MenarcheAge\" IS NULL OR \"MenarcheAge\" BETWEEN 1 AND 30) AND (\"UpperThirdPercent\" IS NULL OR \"UpperThirdPercent\" BETWEEN 0 AND 100) AND (\"MiddleThirdPercent\" IS NULL OR \"MiddleThirdPercent\" BETWEEN 0 AND 100) AND (\"LowerThirdPercent\" IS NULL OR \"LowerThirdPercent\" BETWEEN 0 AND 100) AND (\"MouthOpeningMm\" IS NULL OR \"MouthOpeningMm\" BETWEEN 0 AND 100) AND (\"MandibularDeviationMm\" IS NULL OR \"MandibularDeviationMm\" BETWEEN 0 AND 30) AND (\"RcOcMagnitudeMm\" IS NULL OR \"RcOcMagnitudeMm\" BETWEEN 0 AND 30)");
                t.HasCheckConstraint("CK_OrthodonticVersions_FacialResemblance", "\"FacialResemblance\" IS NULL OR \"FacialResemblance\" IN ('FATHER','MOTHER','OTHER')");
                t.HasCheckConstraint("CK_OrthodonticVersions_CephalicProportion", "\"CephalicProportion\" IS NULL OR \"CephalicProportion\" IN ('MESOCEPHALIC','BRACHYCEPHALIC','DOLICHOCEPHALIC')");
                t.HasCheckConstraint("CK_OrthodonticVersions_FacialSymmetry", "\"FacialSymmetry\" IS NULL OR \"FacialSymmetry\" IN ('SYMMETRIC','ASYMMETRIC')");
                t.HasCheckConstraint("CK_OrthodonticVersions_FacialConvexity", "\"FacialConvexity\" IS NULL OR \"FacialConvexity\" IN ('ORTHOGNATHIC','CONCAVE','CONVEX')");
                t.HasCheckConstraint("CK_OrthodonticVersions_FacialDivergence", "\"FacialDivergence\" IS NULL OR \"FacialDivergence\" IN ('STRAIGHT','ANTERIOR','POSTERIOR')");
                t.HasCheckConstraint("CK_OrthodonticVersions_LipPosture", "\"LipPosture\" IS NULL OR \"LipPosture\" IN ('COMPETENT','INCOMPETENT','NORMAL','LOWER_PROTRUSIVE','LOWER_EVERTED','UPPER_EVERTED','SHORT_UPPER','TONGUE_INTERPOSITION','BIPROTRUSIVE')");
                t.HasCheckConstraint("CK_OrthodonticVersions_PerioralMuscleTone", "\"PerioralMuscleTone\" IS NULL OR \"PerioralMuscleTone\" IN ('NORMAL','HYPOTONIC','HYPERTONIC')");
                t.HasCheckConstraint("CK_OrthodonticVersions_NoseType", "\"NoseType\" IS NULL OR \"NoseType\" IN ('PROMINENT','SMALL','LARGE','POST_SURGERY')");
                t.HasCheckConstraint("CK_OrthodonticVersions_MandibularDeviation", "\"MandibularDeviation\" IS NULL OR \"MandibularDeviation\" IN ('NONE','RIGHT','LEFT')");
                t.HasCheckConstraint("CK_OrthodonticVersions_UpperDentalMidline", "\"UpperDentalMidline\" IS NULL OR \"UpperDentalMidline\" IN ('COINCIDES','RIGHT','LEFT')");
                t.HasCheckConstraint("CK_OrthodonticVersions_LowerDentalMidline", "\"LowerDentalMidline\" IS NULL OR \"LowerDentalMidline\" IN ('COINCIDES','RIGHT','LEFT')");
            });
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.OrthodonticPlanId, x.Revision }).IsUnique();
            e.HasOne<OrthodonticPlan>().WithMany().HasForeignKey(x => x.OrthodonticPlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<OrthodonticVersion>().WithMany().HasForeignKey(x => new { x.OrthodonticPlanId, x.PreviousVersionId })
                .HasPrincipalKey(x => new { x.OrthodonticPlanId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PatientMedicalHistoryReview>().WithMany().HasForeignKey(x => x.MedicalHistoryReviewId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.OrthodonticReason).HasMaxLength(8000);
            e.Property(x => x.FacialResemblance).HasMaxLength(10);
            e.Property(x => x.MedicalTreatmentDetails).HasMaxLength(8000);
            e.Property(x => x.VoiceChangeDetails).HasMaxLength(200);
            e.Property(x => x.CephalicProportion).HasMaxLength(20);
            e.Property(x => x.FacialSymmetry).HasMaxLength(12);
            e.Property(x => x.FacialConvexity).HasMaxLength(12);
            e.Property(x => x.FacialDivergence).HasMaxLength(10);
            e.Property(x => x.LipPosture).HasMaxLength(20);
            e.Property(x => x.PerioralMuscleTone).HasMaxLength(12);
            e.Property(x => x.NoseType).HasMaxLength(12);
            e.Property(x => x.MandibularDeviation).HasMaxLength(5);
            e.Property(x => x.UpperDentalMidline).HasMaxLength(9);
            e.Property(x => x.LowerDentalMidline).HasMaxLength(9);
            e.Property(x => x.HeightM).HasPrecision(5, 2);
            e.Property(x => x.WeightKg).HasPrecision(5, 2);
            e.Property(x => x.UpperThirdPercent).HasPrecision(5, 2);
            e.Property(x => x.MiddleThirdPercent).HasPrecision(5, 2);
            e.Property(x => x.LowerThirdPercent).HasPrecision(5, 2);
            e.Property(x => x.MouthOpeningMm).HasPrecision(5, 2);
            e.Property(x => x.MandibularDeviationMm).HasPrecision(5, 2);
            e.Property(x => x.RcOcMagnitudeMm).HasPrecision(5, 2);
            e.HasMany(x => x.Relatives).WithOne().HasForeignKey(x => x.OrthodonticVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.MedicalHistory).WithOne().HasForeignKey(x => x.OrthodonticVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<OrthodonticRelative>(e => {
            e.ToTable("OrthodonticRelatives", t => t.HasCheckConstraint("CK_OrthodonticRelatives_Domain", "\"Role\" IN ('FATHER','MOTHER') AND (\"HeightM\" IS NULL OR \"HeightM\" BETWEEN 0.3 AND 2.5)"));
            e.HasKey(x => x.Id); e.HasIndex(x => new { x.OrthodonticVersionId, x.Role }).IsUnique();
            e.Property(x => x.Role).HasMaxLength(6); e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.HeightM).HasPrecision(5, 2);
        });
        b.Entity<OrthodonticMedicalCondition>(e => {
            e.ToTable("OrthodonticMedicalConditions"); e.HasKey(x => x.Code);
            e.Property(x => x.Code).HasMaxLength(20); e.Property(x => x.Name).HasMaxLength(100);
            e.HasData(new OrthodonticMedicalCondition { Code = "DIPHTHERIA", Name = "Difteria" },
                new OrthodonticMedicalCondition { Code = "TUBERCULOSIS", Name = "Tuberculosis" },
                new OrthodonticMedicalCondition { Code = "TETANUS", Name = "Tétanos" },
                new OrthodonticMedicalCondition { Code = "MEASLES", Name = "Sarampión" },
                new OrthodonticMedicalCondition { Code = "CHICKENPOX", Name = "Varicela" },
                new OrthodonticMedicalCondition { Code = "HEPATITIS", Name = "Hepatitis" },
                new OrthodonticMedicalCondition { Code = "SCARLET_FEVER", Name = "Escarlatina" },
                new OrthodonticMedicalCondition { Code = "DIABETES", Name = "Diabetes" },
                new OrthodonticMedicalCondition { Code = "RHEUMATIC_FEVER", Name = "Fiebre reumática" },
                new OrthodonticMedicalCondition { Code = "MUMPS", Name = "Parotiditis (paperas)" },
                new OrthodonticMedicalCondition { Code = "ALLERGIES", Name = "Alergias" });
        });
        b.Entity<OrthodonticMedicalAnswer>(e => {
            e.ToTable("OrthodonticMedicalAnswers"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.OrthodonticVersionId, x.Code }).IsUnique();
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasOne<OrthodonticMedicalCondition>().WithMany().HasForeignKey(x => x.Code).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

