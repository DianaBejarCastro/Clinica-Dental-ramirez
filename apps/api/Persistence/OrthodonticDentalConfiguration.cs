using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.DentalCharting;
using ClinicaRamirez.Api.Domain.Identity;
using Microsoft.EntityFrameworkCore;
namespace ClinicaRamirez.Api.Persistence;

public static class OrthodonticDentalConfiguration
{
    public static void ConfigureOrthodonticDental(this ModelBuilder b)
    {
        b.Entity<OrthodonticDentalVersion>(e => {
            e.ToTable("OrthodonticDentalVersions", t => {
                t.HasCheckConstraint("CK_OrthodonticDentalVersions_Revision", "\"Revision\" > 0");
                t.HasCheckConstraint("CK_OrthodonticDentalVersions_Measures", "(\"OverbiteMm\" IS NULL OR \"OverbiteMm\" BETWEEN -30 AND 30) AND (\"OverjetMm\" IS NULL OR \"OverjetMm\" BETWEEN -30 AND 30) AND (\"IntermolarDistanceMm\" IS NULL OR \"IntermolarDistanceMm\" BETWEEN 0 AND 150) AND (\"IntercanineDistanceMm\" IS NULL OR \"IntercanineDistanceMm\" BETWEEN 0 AND 150)");
                foreach (var (field, values) in Domains)
                    t.HasCheckConstraint("CK_OrthodonticDentalVersions_" + field, $"\"{field}\" IS NULL OR \"{field}\" IN ({string.Join(',', values.Select(v => "'" + v + "'"))})");
                t.HasCheckConstraint("CK_OrthodonticDentalVersions_Division", "\"AngleDivision\" IS NULL OR (\"AngleClass\" IS NOT NULL AND \"AngleClass\" = 'CLASS_II')");
                t.HasCheckConstraint("CK_OrthodonticDentalVersions_Crossbite", "\"PosteriorCrossbite\" IS TRUE OR (\"CrossbiteType\" IS NULL AND \"CrossbiteLeft\" IS NULL AND \"CrossbiteRight\" IS NULL)");
            });
            e.HasKey(x => x.Id); e.HasIndex(x => new { x.OrthodonticPlanId, x.Revision }).IsUnique();
            e.HasOne<OrthodonticPlan>().WithMany().HasForeignKey(x => x.OrthodonticPlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<OrthodonticDentalVersion>().WithMany().HasForeignKey(x => new { x.OrthodonticPlanId, x.PreviousVersionId })
                .HasPrincipalKey(x => new { x.OrthodonticPlanId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
            foreach (var (field, _) in Domains) e.Property<string?>(field).HasMaxLength(20);
            e.Property(x => x.RadiographicFindings).HasMaxLength(8000);
            e.Property(x => x.OverbiteMm).HasPrecision(5, 2); e.Property(x => x.OverjetMm).HasPrecision(5, 2);
            e.Property(x => x.IntermolarDistanceMm).HasPrecision(5, 2); e.Property(x => x.IntercanineDistanceMm).HasPrecision(5, 2);
            e.HasMany(x => x.ToothWidths).WithOne().HasForeignKey(x => x.OrthodonticDentalVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Arches).WithOne().HasForeignKey(x => x.OrthodonticDentalVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Radiographs).WithOne().HasForeignKey(x => x.OrthodonticDentalVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Referrals).WithOne().HasForeignKey(x => x.OrthodonticDentalVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<OrthodonticDentalWidth>(e => {
            e.ToTable("OrthodonticDentalWidths", t => t.HasCheckConstraint("CK_OrthodonticDentalWidths_Width", "\"WidthMm\" > 0 AND \"WidthMm\" <= 30"));
            e.HasKey(x => x.Id); e.HasIndex(x => new { x.OrthodonticDentalVersionId, x.DentalToothId }).IsUnique();
            e.Property(x => x.WidthMm).HasPrecision(4, 2);
            e.HasOne<DentalTooth>().WithMany().HasForeignKey(x => x.DentalToothId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<OrthodonticDentalArch>(e => {
            e.ToTable("OrthodonticDentalArches", t => {
                t.HasCheckConstraint("CK_OrthodonticDentalArches_Arch", "\"Arch\" IN ('UPPER','LOWER')");
                t.HasCheckConstraint("CK_OrthodonticDentalArches_Space", "\"AvailableSpaceMm\" IS NULL OR \"AvailableSpaceMm\" BETWEEN 0 AND 200");
                t.HasCheckConstraint("CK_OrthodonticDentalArches_Diagnosis", "\"Diagnosis\" IS NULL OR \"Diagnosis\" IN ('NONE','MILD_CROWDING','MODERATE_CROWDING','SEVERE_CROWDING','SPACING')");
            });
            e.HasKey(x => x.Id); e.HasIndex(x => new { x.OrthodonticDentalVersionId, x.Arch }).IsUnique();
            e.Property(x => x.Arch).HasMaxLength(5); e.Property(x => x.Diagnosis).HasMaxLength(20); e.Property(x => x.AvailableSpaceMm).HasPrecision(5, 2);
        });
        b.Entity<OrthodonticDentalRadiograph>(e => {
            e.ToTable("OrthodonticDentalRadiographs", t => t.HasCheckConstraint("CK_OrthodonticDentalRadiographs_Kind", "\"Kind\" IN ('PANORAMIC','PERIAPICAL')"));
            e.HasKey(x => x.Id); e.HasIndex(x => new { x.OrthodonticDentalVersionId, x.RadiographId }).IsUnique();
            e.Property(x => x.Kind).HasMaxLength(10);
            e.HasOne<RadiographStudy>().WithMany().HasForeignKey(x => x.RadiographId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<OrthodonticReferralSpecialty>(e => {
            e.ToTable("OrthodonticReferralSpecialties"); e.HasKey(x => x.Code); e.Property(x => x.Code).HasMaxLength(20); e.Property(x => x.Name).HasMaxLength(100);
            e.HasData(new OrthodonticReferralSpecialty { Code="PERIODONTICS", Name="Periodoncia" }, new OrthodonticReferralSpecialty { Code="ENDODONTICS", Name="Endodoncia" },
                new OrthodonticReferralSpecialty { Code="OPERATIVE", Name="Operatoria" }, new OrthodonticReferralSpecialty { Code="PROSTHODONTICS", Name="Prótesis" },
                new OrthodonticReferralSpecialty { Code="ENT", Name="Otorrinolaringología" }, new OrthodonticReferralSpecialty { Code="SPEECH_THERAPY", Name="Foniatría / Terapia de lenguaje" },
                new OrthodonticReferralSpecialty { Code="SURGERY", Name="Cirugía" }, new OrthodonticReferralSpecialty { Code="OTHER", Name="Otras" });
        });
        b.Entity<OrthodonticDentalReferral>(e => {
            e.ToTable("OrthodonticDentalReferrals"); e.HasKey(x => x.Id); e.HasIndex(x => new { x.OrthodonticDentalVersionId, x.Code }).IsUnique();
            e.Property(x => x.Code).HasMaxLength(20); e.Property(x => x.Details).HasMaxLength(2000);
            e.HasOne<OrthodonticReferralSpecialty>().WithMany().HasForeignKey(x => x.Code).OnDelete(DeleteBehavior.Restrict);
        });
    }
    internal static readonly (string Field, string[] Values)[] Domains = [
        ("BoltonAnteriorDiagnosis", ["NORMAL","UPPER_EXCESS","LOWER_EXCESS"]), ("BoltonTotalDiagnosis", ["NORMAL","UPPER_EXCESS","LOWER_EXCESS"]),
        ("UpperArchShape", ["OVOID","SQUARE","TRIANGULAR"]), ("LowerArchShape", ["OVOID","SQUARE","TRIANGULAR"]),
        ("ArchHeight", ["CONTRACTED","NORMAL"]), ("ArchWidth", ["ANCHOR_FLAT","NORMAL"]),
        ("DentalAlignment", ["ADEQUATE","MILD_CROWDING","MODERATE_CROWDING","SEVERE_CROWDING"]),
        ("AngleClass", ["CLASS_I","CLASS_II","CLASS_III"]), ("AngleDivision", ["DIV_1","DIV_2"]),
        ("SpeeCurve", ["FLAT","MODERATE","ACCENTUATED"]), ("CrossbiteType", ["UNILATERAL","BILATERAL"])];
}
