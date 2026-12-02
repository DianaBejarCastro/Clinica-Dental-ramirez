using ClinicaRamirez.Api.Domain.Identity;
using ClinicaRamirez.Api.Domain.Patients;
using ClinicaRamirez.Api.Domain.ClinicAdministration;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ClinicMediaItem> ClinicMediaItems => Set<ClinicMediaItem>();
    public DbSet<ClinicFeaturedDoctor> ClinicFeaturedDoctors => Set<ClinicFeaturedDoctor>();
    public DbSet<ClinicService> ClinicServices => Set<ClinicService>();
    public DbSet<ClinicSiteImage> ClinicSiteImages => Set<ClinicSiteImage>();
    public DbSet<ClinicSocialNetwork> ClinicSocialNetworks => Set<ClinicSocialNetwork>();
    public DbSet<ClinicaRamirez.Api.Domain.Appointments.Appointment> Appointments => Set<ClinicaRamirez.Api.Domain.Appointments.Appointment>();
    public DbSet<PatientProfile> PatientProfiles => Set<PatientProfile>();
    public DbSet<PatientAdmission> PatientAdmissions => Set<PatientAdmission>();
    public DbSet<ClinicaRamirez.Api.Domain.DentalAssistants.DentalAssistantProfile> DentalAssistantProfiles => Set<ClinicaRamirez.Api.Domain.DentalAssistants.DentalAssistantProfile>();
    public DbSet<UserProfilePhoto> UserProfilePhotos => Set<UserProfilePhoto>();
    public DbSet<UserExternalLogin> UserExternalLogins => Set<UserExternalLogin>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Center> Centers => Set<Center>();
    public DbSet<DoctorProfile> DoctorProfiles => Set<DoctorProfile>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<DoctorSpecialty> DoctorSpecialties => Set<DoctorSpecialty>();
    public DbSet<DoctorCenter> DoctorCenters => Set<DoctorCenter>();
    public DbSet<DoctorSchedule> DoctorSchedules => Set<DoctorSchedule>();

    private void PrepareClinicalCare()
    {
        ChangeTracker.DetectChanges();
        foreach (var entry in ChangeTracker.Entries<ClinicaRamirez.Api.Domain.ClinicalCare.RadiographStudy>())
        {
            if (entry.State == EntityState.Modified &&
                ((string?)entry.OriginalValues["Status"] != "PENDING" ||
                 entry.Properties.Any(p => p.IsModified && p.Metadata.Name != "Status") ||
                 entry.Entity.Status is not ("READY" or "CLEANED")))
                throw new InvalidOperationException("Los estudios radiográficos son inmutables.");
        }

        foreach (var entry in ChangeTracker.Entries().Where(e => e.Entity is ClinicaRamirez.Api.Domain.ClinicalCare.IClinicalRecord))
        {
            if (entry.State == EntityState.Deleted || entry.Entity is ClinicaRamirez.Api.Domain.ClinicalCare.IClinicalImmutable && entry.State == EntityState.Modified)
                throw new InvalidOperationException("El historial clínico es inmutable; utilice una nueva revisión o adenda.");
            if (entry.Entity is ClinicaRamirez.Api.Domain.ClinicalCare.SoapNote && entry.State == EntityState.Modified
                && (string?)entry.OriginalValues["Status"] == "SIGNED")
                throw new InvalidOperationException("Una nota firmada no puede modificarse.");
        }
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.ConfigureClinicAdministration();
        b.ConfigureClinicMedia();
        b.ConfigureClinicServices();
        b.ConfigureClinicFeaturedDoctors();
        b.ConfigureUserProfilePhotos();
        b.ConfigureClinicSiteImages();
        b.ConfigureClinicSocialNetworks();
        b.ConfigurePatients();
        b.ConfigureExternalLogins();
        b.ConfigureDentalAssistants();
        b.ConfigureAppointments();
        b.ConfigureClinicalCare();
        b.ConfigurePatientConsultations();
        b.ConfigureImplantSurgery();
        b.ConfigureOrthodontics();
        b.ConfigureOrthodonticDental();
        b.ConfigurePatientTreatmentBilling();
        b.ConfigureRadiographs();
        b.ConfigureDentalCharting();
        b.ConfigureToothClinical();
        b.ConfigureInventory();
        b.Entity<User>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.PasswordHash).HasMaxLength(1024);
            e.Property(x => x.DocumentNumber).HasMaxLength(50);
            e.Property(x => x.DocumentType).HasMaxLength(8);
            e.Property(x => x.DocumentCountryCode).HasMaxLength(2);
            e.Property(x => x.Gender).HasMaxLength(50);
            e.Property(x => x.Address).HasMaxLength(500);
            e.Property(x => x.CanLogin).HasDefaultValue(true);
            e.HasIndex(x => new { x.DocumentType, x.DocumentCountryCode, x.DocumentNumber }).IsUnique().HasFilter("\"DocumentNumber\" IS NOT NULL").HasDatabaseName("IX_Users_IdentityDocument");
            e.HasIndex(x => x.LastName);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL");
            e.ToTable("Users", t => {
                t.HasCheckConstraint("CK_Users_EmailNormalized", "\"Email\" = lower(btrim(\"Email\")) AND length(\"Email\") > 3");
                t.HasCheckConstraint("CK_Users_Names", "length(btrim(\"FirstName\")) > 0 AND length(\"LastName\") >= 0");
                t.HasCheckConstraint("CK_Users_Login", "(NOT \"CanLogin\" AND \"PasswordHash\" IS NULL) OR (\"CanLogin\" AND \"Email\" IS NOT NULL AND (\"PasswordHash\" IS NULL OR length(\"PasswordHash\") > 0))");
                t.HasCheckConstraint("CK_Users_IdentityDocument", "(\"DocumentType\" IS NULL AND \"DocumentNumber\" IS NULL AND \"DocumentCountryCode\" IS NULL) OR (\"DocumentType\" IS NOT NULL AND \"DocumentType\" IN ('CI', 'PASSPORT') AND \"DocumentNumber\" IS NOT NULL AND length(btrim(\"DocumentNumber\")) > 0 AND \"DocumentNumber\" = upper(btrim(\"DocumentNumber\")) AND \"DocumentCountryCode\" IS NOT NULL AND \"DocumentCountryCode\" ~ '^[A-Z]{2}$' AND (\"DocumentType\" <> 'CI' OR \"DocumentCountryCode\" = 'BO'))");
            });
        });
        b.Entity<Role>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.Code).HasMaxLength(80).IsRequired();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => x.Name).IsUnique();
            e.ToTable("Roles", t => t.HasCheckConstraint("CK_Roles_Code", "\"Code\" ~ '^[A-Z][A-Z0-9_]*$'"));
        });
        b.Entity<Permission>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.Code).HasMaxLength(100).IsRequired();
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.Module).HasMaxLength(80).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => x.Module);
        });
        b.Entity<UserRole>(e => {
            e.HasKey(x => new { x.UserId, x.RoleId });
            e.HasOne(x => x.User).WithMany(x => x.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.AssignedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<RolePermission>(e => {
            e.HasKey(x => new { x.RoleId, x.PermissionId });
            e.HasOne(x => x.Role).WithMany(x => x.RolePermissions).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Permission).WithMany().HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<RefreshToken>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            e.Property(x => x.CreatedByIp).HasMaxLength(64);
            e.Property(x => x.RevokedByIp).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.ExpiresAt);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<RefreshToken>().WithMany().HasForeignKey(x => x.ReplacedByTokenId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable("RefreshTokens", t => {
                t.HasCheckConstraint("CK_RefreshTokens_Expiry", "\"ExpiresAt\" > \"CreatedAt\"");
                t.HasCheckConstraint("CK_RefreshTokens_Hash", "length(\"TokenHash\") = 64");
            });
        });
        b.Entity<AuditLog>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.Action).HasMaxLength(80).IsRequired();
            e.Property(x => x.Entity).HasMaxLength(80).IsRequired();
            e.Property(x => x.IpAddress).HasMaxLength(64);
            e.Property(x => x.UserAgent).HasMaxLength(512);
            e.Property(x => x.MetadataJson).HasColumnType("jsonb");
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => new { x.Entity, x.EntityId });
            e.HasIndex(x => x.Action);
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        PrepareClinicalCare();
        PreparePatients();
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is IAdministrativeRecord record)
            {
                if (entry.State == EntityState.Deleted)
                    throw new InvalidOperationException("Utilice desactivaciÃ³n lÃ³gica.");
                if (entry.State is EntityState.Added or EntityState.Modified)
                    record.UpdatedAt = DateTime.UtcNow;
            }
            if (entry.Entity is AuditLog && entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("La auditorÃ­a es inmutable.");
            if (entry.State == EntityState.Deleted && (entry.Entity is User || entry.Entity is Role))
                throw new InvalidOperationException("Utilice desactivaciÃ³n lÃ³gica.");
            if (entry.Entity is User user && entry.State is EntityState.Added or EntityState.Modified)
            {
                user.Email = user.Email?.Trim().ToLowerInvariant();
                user.UpdatedAt = DateTime.UtcNow;
            }
            if (entry.Entity is Role role && entry.State is EntityState.Added or EntityState.Modified)
                role.UpdatedAt = DateTime.UtcNow;
        }
        return base.SaveChangesAsync(cancellationToken);
    }

    private void PreparePatients()
    {
        foreach (var entry in ChangeTracker.Entries<ClinicSocialNetwork>())
        {
            if (entry.State == EntityState.Deleted) throw new InvalidOperationException("Utilice desactivaciÃ³n lÃ³gica de redes sociales.");
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = DateTime.UtcNow;
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.UpdatedAt = DateTime.UtcNow;
        }
        foreach (var entry in ChangeTracker.Entries<ClinicSocialNetwork>())
        {
            if (entry.State == EntityState.Deleted) throw new InvalidOperationException("Utilice desactivaciÃ³n lÃ³gica de redes sociales.");
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = DateTime.UtcNow;
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.UpdatedAt = DateTime.UtcNow;
        }
        foreach (var entry in ChangeTracker.Entries<ClinicaRamirez.Api.Domain.Appointments.Appointment>())
        {
            if (entry.State == EntityState.Deleted) throw new InvalidOperationException("Utilice cancelaciÃ³n de citas.");
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = DateTime.UtcNow;
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.UpdatedAt = DateTime.UtcNow;
        }
        foreach (var entry in ChangeTracker.Entries<User>().Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            var user = entry.Entity;
            user.Email = string.IsNullOrWhiteSpace(user.Email) ? null : user.Email.Trim().ToLowerInvariant();
            (user.DocumentType, user.DocumentNumber, user.DocumentCountryCode) = ClinicaRamirez.Api.Application.Identity.IdentityDocument.Normalize(user.DocumentType, user.DocumentNumber, user.DocumentCountryCode);
            if (user.CanLogin ? string.IsNullOrWhiteSpace(user.Email) || (string.IsNullOrWhiteSpace(user.PasswordHash) && !ChangeTracker.Entries<UserExternalLogin>().Any(x => x.Entity.UserId == user.Id && x.State != EntityState.Deleted) && !UserExternalLogins.Any(x => x.UserId == user.Id)) : user.PasswordHash != null)
                throw new InvalidOperationException("Invalid access credentials invariant.");
            if (user.BirthDate > ClinicaRamirez.Api.DTOs.LocalBirthDateAttribute.Today)
                throw new ClinicaRamirez.Api.Application.Identity.ApiException(400, "BirthDate cannot be in the future.");
            user.UpdatedAt = DateTime.UtcNow;
        }
        foreach (var entry in ChangeTracker.Entries<PatientProfile>())
        {
            if (entry.State == EntityState.Deleted) throw new InvalidOperationException("Utilice desactivaciÃ³n lÃ³gica de pacientes.");
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = DateTime.UtcNow;
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.UpdatedAt = DateTime.UtcNow;
        }
    }
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PrepareClinicalCare();
        PreparePatients();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        PrepareClinicalCare();
        PreparePatients();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
