// Target model captured from the reviewed source snapshot; not generated against a database.
using System;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClinicaRamirez.Api.Persistence.Migrations
{
    public sealed partial class AddStandaloneChargesAndCorrections
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.3")
                .HasAnnotation("Relational:MaxIdentifierLength", 63);

            NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Appointments.Appointment", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateOnly>("AppointmentDate")
                        .HasColumnType("date");

                    b.Property<Guid>("CenterId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("CreatedByUserId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("DoctorId")
                        .HasColumnType("uuid");

                    b.Property<TimeOnly>("EndTime")
                        .HasColumnType("time without time zone");

                    b.Property<string>("Notes")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("PatientId")
                        .HasColumnType("uuid");

                    b.Property<string>("Reason")
                        .HasMaxLength(1000)
                        .HasColumnType("character varying(1000)");

                    b.Property<Guid>("SpecialtyId")
                        .HasColumnType("uuid");

                    b.Property<TimeOnly>("StartTime")
                        .HasColumnType("time without time zone");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("CreatedByUserId");

                    b.HasIndex("SpecialtyId");

                    b.HasIndex("Status");

                    b.HasIndex("CenterId", "AppointmentDate");

                    b.HasIndex("PatientId", "AppointmentDate");

                    b.HasIndex("DoctorId", "AppointmentDate", "StartTime");

                    b.ToTable("Appointments", null, t =>
                        {
                            t.HasCheckConstraint("CK_Appointments_Status", "\"Status\" IN ('SCHEDULED','CONFIRMED','IN_PROGRESS','COMPLETED','CANCELLED','NO_SHOW')");

                            t.HasCheckConstraint("CK_Appointments_Time", "\"StartTime\" < \"EndTime\"");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.Center", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Address")
                        .IsRequired()
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)");

                    b.Property<string>("City")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<Guid>("ClinicId")
                        .HasColumnType("uuid");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)");

                    b.Property<string>("Country")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Department")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<string>("Description")
                        .HasMaxLength(2000)
                        .HasColumnType("character varying(2000)");

                    b.Property<string>("Email")
                        .HasMaxLength(254)
                        .HasColumnType("character varying(254)");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<bool>("IsMain")
                        .HasColumnType("boolean");

                    b.Property<decimal?>("Latitude")
                        .HasPrecision(10, 7)
                        .HasColumnType("numeric(10,7)");

                    b.Property<decimal?>("Longitude")
                        .HasPrecision(10, 7)
                        .HasColumnType("numeric(10,7)");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<string>("Phone")
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Whatsapp")
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.HasKey("Id");

                    b.HasIndex("ClinicId")
                        .IsUnique()
                        .HasDatabaseName("IX_Centers_ActiveMain")
                        .HasFilter("\"IsMain\" AND \"IsActive\"");

                    b.HasIndex("Code")
                        .IsUnique();

                    b.HasIndex("ClinicId", "IsActive");

                    b.ToTable("Centers", null, t =>
                        {
                            t.HasCheckConstraint("CK_Centers_Code", "\"Code\" ~ '^[A-Z][A-Z0-9_]*$'");

                            t.HasCheckConstraint("CK_Centers_Latitude", "\"Latitude\" IS NULL OR \"Latitude\" BETWEEN -90 AND 90");

                            t.HasCheckConstraint("CK_Centers_Longitude", "\"Longitude\" IS NULL OR \"Longitude\" BETWEEN -180 AND 180");

                            t.HasCheckConstraint("CK_Centers_RequiredText", "length(btrim(\"Name\")) > 0 AND length(btrim(\"Address\")) > 0 AND length(btrim(\"Country\")) > 0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.Clinic", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Description")
                        .HasMaxLength(2000)
                        .HasColumnType("character varying(2000)");

                    b.Property<string>("Email")
                        .HasMaxLength(254)
                        .HasColumnType("character varying(254)");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<string>("LegalName")
                        .HasMaxLength(250)
                        .HasColumnType("character varying(250)");

                    b.Property<string>("LogoContentType")
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<byte[]>("LogoData")
                        .HasColumnType("bytea");

                    b.Property<string>("LogoFileName")
                        .HasMaxLength(255)
                        .HasColumnType("character varying(255)");

                    b.Property<long?>("LogoSize")
                        .HasColumnType("bigint");

                    b.Property<DateTime?>("LogoUpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("LogoUrl")
                        .HasMaxLength(2048)
                        .HasColumnType("character varying(2048)");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<string>("Phone")
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<string>("TaxId")
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Whatsapp")
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.HasKey("Id");

                    b.ToTable("Clinics", null, t =>
                        {
                            t.HasCheckConstraint("CK_Clinics_Name", "length(btrim(\"Name\")) > 0");

                            t.HasCheckConstraint("CK_Clinics_Singleton", "\"Id\" = '00000000-0000-0000-0000-000000000001'::uuid");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicFeaturedDoctor", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("ClinicId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("DisplayOrder")
                        .HasColumnType("integer");

                    b.Property<Guid>("DoctorProfileId")
                        .HasColumnType("uuid");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("DoctorProfileId");

                    b.HasIndex("ClinicId", "DoctorProfileId")
                        .IsUnique();

                    b.ToTable("ClinicFeaturedDoctors", null, t =>
                        {
                            t.HasCheckConstraint("CK_ClinicFeaturedDoctors_Order", "\"DisplayOrder\" >= 0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicMediaAsset", b =>
                {
                    b.Property<Guid>("MediaItemId")
                        .HasColumnType("uuid");

                    b.Property<long>("FileSizeBytes")
                        .HasColumnType("bigint");

                    b.Property<int?>("Height")
                        .HasColumnType("integer");

                    b.Property<byte[]>("ImageData")
                        .HasColumnType("bytea");

                    b.Property<string>("MimeType")
                        .IsRequired()
                        .HasMaxLength(40)
                        .HasColumnType("character varying(40)");

                    b.Property<string>("OriginalFileName")
                        .IsRequired()
                        .HasMaxLength(255)
                        .HasColumnType("character varying(255)");

                    b.Property<string>("StorageKey")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<byte[]>("ThumbnailData")
                        .HasColumnType("bytea");

                    b.Property<int?>("Width")
                        .HasColumnType("integer");

                    b.HasKey("MediaItemId");

                    b.ToTable("ClinicMediaAssets", null, t =>
                        {
                            t.HasCheckConstraint("CK_MediaAsset_Storage", "(\"ImageData\" IS NOT NULL AND \"StorageKey\" IS NULL AND \"FileSizeBytes\" BETWEEN 1 AND 10485760) OR (\"ImageData\" IS NULL AND \"StorageKey\" IS NOT NULL AND \"FileSizeBytes\" BETWEEN 1 AND 52428800)");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicMediaExternalSource", b =>
                {
                    b.Property<Guid>("MediaItemId")
                        .HasColumnType("uuid");

                    b.Property<string>("ExternalId")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<string>("ExternalUrl")
                        .IsRequired()
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)");

                    b.HasKey("MediaItemId");

                    b.ToTable("ClinicMediaExternalSources", (string)null);
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicMediaItem", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("AltText")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)");

                    b.Property<string>("Caption")
                        .HasMaxLength(1000)
                        .HasColumnType("character varying(1000)");

                    b.Property<Guid>("ClinicId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<Guid?>("LegacyImageId")
                        .HasColumnType("uuid");

                    b.Property<string>("MediaType")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.Property<int>("SortOrder")
                        .HasColumnType("integer");

                    b.Property<string>("Title")
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("LegacyImageId")
                        .IsUnique();

                    b.HasIndex("ClinicId", "IsActive", "SortOrder");

                    b.ToTable("ClinicMediaItems", null, t =>
                        {
                            t.HasCheckConstraint("CK_ClinicMedia_Order", "\"SortOrder\" >= 0");

                            t.HasCheckConstraint("CK_ClinicMedia_Type", "\"MediaType\" IN ('IMAGE','VIDEO_UPLOAD','TIKTOK')");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicService", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("ClinicId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("DisplayOrder")
                        .HasColumnType("integer");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<bool>("IsPublic")
                        .HasColumnType("boolean");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(120)
                        .HasColumnType("character varying(120)");

                    b.Property<string>("ShortDescription")
                        .IsRequired()
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)");

                    b.Property<Guid?>("SpecialtyId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("VisualVariant")
                        .IsRequired()
                        .HasMaxLength(16)
                        .HasColumnType("character varying(16)");

                    b.HasKey("Id");

                    b.HasIndex("SpecialtyId");

                    b.HasIndex("ClinicId", "IsActive", "IsPublic", "DisplayOrder");

                    b.ToTable("ClinicServices", null, t =>
                        {
                            t.HasCheckConstraint("CK_ClinicServices_Name", "length(btrim(\"Name\")) > 0");

                            t.HasCheckConstraint("CK_ClinicServices_Order", "\"DisplayOrder\" >= 0");

                            t.HasCheckConstraint("CK_ClinicServices_Variant", "\"VisualVariant\" IN ('TEAL','CYAN','NAVY','AQUA','MINT','DARK_TEAL')");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicSiteImage", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("AltText")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)");

                    b.Property<Guid>("ClinicId")
                        .HasColumnType("uuid");

                    b.Property<string>("ContentType")
                        .IsRequired()
                        .HasMaxLength(40)
                        .HasColumnType("character varying(40)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("FileName")
                        .HasMaxLength(255)
                        .HasColumnType("character varying(255)");

                    b.Property<decimal?>("FocalPointX")
                        .HasPrecision(6, 5)
                        .HasColumnType("numeric(6,5)");

                    b.Property<decimal?>("FocalPointY")
                        .HasPrecision(6, 5)
                        .HasColumnType("numeric(6,5)");

                    b.Property<int>("Height")
                        .HasColumnType("integer");

                    b.Property<byte[]>("ImageData")
                        .IsRequired()
                        .HasColumnType("bytea");

                    b.Property<string>("ImageType")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<long>("Size")
                        .HasColumnType("bigint");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("Width")
                        .HasColumnType("integer");

                    b.HasKey("Id");

                    b.HasIndex("ClinicId", "ImageType")
                        .IsUnique();

                    b.ToTable("ClinicSiteImages", null, t =>
                        {
                            t.HasCheckConstraint("CK_ClinicSiteImages_Content", "\"ContentType\" IN ('image/png','image/jpeg','image/webp') AND \"Size\" > 0 AND \"Size\" <= 10485760 AND octet_length(\"ImageData\") = \"Size\"");

                            t.HasCheckConstraint("CK_ClinicSiteImages_FocalPoint", "(\"FocalPointX\" IS NULL OR \"FocalPointX\" BETWEEN 0 AND 1) AND (\"FocalPointY\" IS NULL OR \"FocalPointY\" BETWEEN 0 AND 1)");

                            t.HasCheckConstraint("CK_ClinicSiteImages_Purpose", "(\"ImageType\" = 'HERO' AND \"Width\" = 1916 AND \"Height\" = 821) OR (\"ImageType\" = 'CARE' AND \"Width\" = 1200 AND \"Height\" = 1350)");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicSocialNetwork", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("ClinicId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("DisplayOrder")
                        .HasColumnType("integer");

                    b.Property<bool>("IsActive")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("boolean")
                        .HasDefaultValue(true);

                    b.Property<string>("LogoContentType")
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<byte[]>("LogoData")
                        .HasColumnType("bytea");

                    b.Property<string>("LogoFileName")
                        .HasMaxLength(255)
                        .HasColumnType("character varying(255)");

                    b.Property<long?>("LogoSize")
                        .HasColumnType("bigint");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Url")
                        .IsRequired()
                        .HasMaxLength(1000)
                        .HasColumnType("character varying(1000)");

                    b.HasKey("Id");

                    b.HasIndex("ClinicId");

                    b.HasIndex("ClinicId", "DisplayOrder");

                    b.HasIndex("ClinicId", "IsActive");

                    b.HasIndex("ClinicId", "Url")
                        .IsUnique();

                    b.ToTable("ClinicSocialNetworks", null, t =>
                        {
                            t.HasCheckConstraint("CK_ClinicSocialNetworks_Name", "length(btrim(\"Name\")) > 0 AND \"Name\" = btrim(\"Name\")");

                            t.HasCheckConstraint("CK_ClinicSocialNetworks_Order", "\"DisplayOrder\" >= 0");

                            t.HasCheckConstraint("CK_ClinicSocialNetworks_Url", "\"Url\" ~* '^https?://[^[:space:]]+$'");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorCenter", b =>
                {
                    b.Property<Guid>("DoctorId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("CenterId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("AssignedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.HasKey("DoctorId", "CenterId");

                    b.HasIndex("CenterId");

                    b.ToTable("DoctorCenters");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Bio")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<string>("ProfessionalLicense")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("IsActive");

                    b.HasIndex("ProfessionalLicense")
                        .IsUnique()
                        .HasFilter("\"ProfessionalLicense\" IS NOT NULL");

                    b.HasIndex("UserId")
                        .IsUnique();

                    b.ToTable("DoctorProfiles", null, t =>
                        {
                            t.HasCheckConstraint("CK_DoctorProfiles_License", "\"ProfessionalLicense\" IS NULL OR (length(btrim(\"ProfessionalLicense\")) > 0 AND \"ProfessionalLicense\" = upper(btrim(\"ProfessionalLicense\")))");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorSchedule", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<TimeOnly?>("BreakEnd")
                        .HasColumnType("time without time zone");

                    b.Property<TimeOnly?>("BreakStart")
                        .HasColumnType("time without time zone");

                    b.Property<Guid>("CenterId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("DayOfWeek")
                        .HasColumnType("integer");

                    b.Property<Guid>("DoctorId")
                        .HasColumnType("uuid");

                    b.Property<TimeOnly>("EndTime")
                        .HasColumnType("time without time zone");

                    b.Property<bool>("HasBreak")
                        .HasColumnType("boolean");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<TimeOnly>("StartTime")
                        .HasColumnType("time without time zone");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("CenterId");

                    b.HasIndex("DoctorId", "CenterId");

                    b.HasIndex("DoctorId", "DayOfWeek", "IsActive");

                    b.ToTable("DoctorSchedules", null, t =>
                        {
                            t.HasCheckConstraint("CK_DoctorSchedules_Break", "(NOT \"HasBreak\" AND \"BreakStart\" IS NULL AND \"BreakEnd\" IS NULL) OR (\"HasBreak\" AND \"BreakStart\" IS NOT NULL AND \"BreakEnd\" IS NOT NULL AND \"StartTime\" < \"BreakStart\" AND \"BreakStart\" < \"BreakEnd\" AND \"BreakEnd\" < \"EndTime\")");

                            t.HasCheckConstraint("CK_DoctorSchedules_Day", "\"DayOfWeek\" BETWEEN 1 AND 7");

                            t.HasCheckConstraint("CK_DoctorSchedules_Times", "\"StartTime\" < \"EndTime\"");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorSpecialty", b =>
                {
                    b.Property<Guid>("DoctorId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("SpecialtyId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("AssignedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("DoctorId", "SpecialtyId");

                    b.HasIndex("SpecialtyId");

                    b.ToTable("DoctorSpecialties");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.Specialty", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Description")
                        .HasMaxLength(2000)
                        .HasColumnType("character varying(2000)");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("Code")
                        .IsUnique();

                    b.HasIndex("Name")
                        .IsUnique();

                    b.ToTable("Specialties", null, t =>
                        {
                            t.HasCheckConstraint("CK_Specialties_Code", "\"Code\" ~ '^[A-Z][A-Z0-9_]*$'");

                            t.HasCheckConstraint("CK_Specialties_Name", "length(btrim(\"Name\")) > 0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.ClinicalEncounter", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("AppointmentId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("DoctorProfileId")
                        .HasColumnType("uuid");

                    b.Property<DateTime?>("EndedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("MedicalHistoryReviewId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("PatientProfileId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("StartedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<Guid>("TreatmentEpisodeId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("AppointmentId")
                        .IsUnique();

                    b.HasIndex("DoctorProfileId");

                    b.HasIndex("MedicalHistoryReviewId");

                    b.HasIndex("PatientProfileId");

                    b.HasIndex("TreatmentEpisodeId");

                    b.ToTable("ClinicalEncounters", null, t =>
                        {
                            t.HasCheckConstraint("CK_ClinicalEncounters_Domain", "\"Status\" IN ('OPEN','COMPLETED') AND (\"EndedAt\" IS NULL OR \"EndedAt\">=\"StartedAt\")");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.PatientAllergyEntry", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<bool>("IsCurrentlyActive")
                        .HasColumnType("boolean");

                    b.Property<Guid>("MedicalHistoryReviewId")
                        .HasColumnType("uuid");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<string>("Reaction")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<DateTime>("RecordedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Severity")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.HasKey("Id");

                    b.HasIndex("MedicalHistoryReviewId");

                    b.ToTable("PatientAllergyEntries", null, t =>
                        {
                            t.HasCheckConstraint("CK_PatientAllergyEntries_Domain", "length(btrim(\"Name\"))>0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.PatientConditionEntry", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("ConditionName")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<string>("Details")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<bool>("IsCurrentlyActive")
                        .HasColumnType("boolean");

                    b.Property<Guid>("MedicalHistoryReviewId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("RecordedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("MedicalHistoryReviewId");

                    b.ToTable("PatientConditionEntries", null, t =>
                        {
                            t.HasCheckConstraint("CK_PatientConditionEntries_Domain", "length(btrim(\"ConditionName\"))>0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.PatientMedicalHistoryReview", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<bool>("NoKnownAllergies")
                        .HasColumnType("boolean");

                    b.Property<string>("Notes")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<Guid>("PatientProfileId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("ReviewedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("ReviewedByUserId")
                        .HasColumnType("uuid");

                    b.Property<Guid?>("StateReviewId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("ReviewedByUserId");

                    b.HasIndex("StateReviewId");

                    b.HasIndex("PatientProfileId", "ReviewedAt");

                    b.ToTable("PatientMedicalHistoryReviews", null, t =>
                        {
                            t.HasCheckConstraint("CK_PatientMedicalHistoryReviews_Domain", "\"StateReviewId\" IS NULL OR \"StateReviewId\" <> \"Id\"");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.PatientMedicationEntry", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Dose")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<string>("Frequency")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<bool>("IsCurrentlyActive")
                        .HasColumnType("boolean");

                    b.Property<Guid>("MedicalHistoryReviewId")
                        .HasColumnType("uuid");

                    b.Property<string>("MedicationName")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<string>("Reason")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<DateTime>("RecordedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("MedicalHistoryReviewId");

                    b.ToTable("PatientMedicationEntries", null, t =>
                        {
                            t.HasCheckConstraint("CK_PatientMedicationEntries_Domain", "length(btrim(\"MedicationName\"))>0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.RadiographFile", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("FileName")
                        .IsRequired()
                        .HasMaxLength(255)
                        .HasColumnType("character varying(255)");

                    b.Property<int>("Height")
                        .HasColumnType("integer");

                    b.Property<string>("MimeType")
                        .IsRequired()
                        .HasMaxLength(32)
                        .HasColumnType("character varying(32)");

                    b.Property<string>("ObjectKey")
                        .IsRequired()
                        .HasMaxLength(128)
                        .HasColumnType("character varying(128)");

                    b.Property<string>("Sha256")
                        .IsRequired()
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<long>("SizeBytes")
                        .HasColumnType("bigint");

                    b.Property<Guid>("StudyId")
                        .HasColumnType("uuid");

                    b.Property<int>("Width")
                        .HasColumnType("integer");

                    b.HasKey("Id");

                    b.HasIndex("ObjectKey")
                        .IsUnique();

                    b.HasIndex("StudyId");

                    b.ToTable("RadiographFiles", null, t =>
                        {
                            t.HasCheckConstraint("CK_RadiographFiles_Size", "\"SizeBytes\" > 0 AND \"SizeBytes\" <= 20971520 AND \"Width\" > 0 AND \"Height\" > 0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.RadiographStudy", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateOnly>("AcquiredOn")
                        .HasColumnType("date");

                    b.Property<Guid>("ClinicId")
                        .HasColumnType("uuid");

                    b.Property<Guid?>("ClinicalEncounterId")
                        .HasColumnType("uuid");

                    b.Property<int?>("DentalToothId")
                        .HasColumnType("integer");

                    b.Property<string>("Findings")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("Notes")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("PatientProfileId")
                        .HasColumnType("uuid");

                    b.Property<string>("Region")
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(12)
                        .HasColumnType("character varying(12)");

                    b.Property<string>("StudyType")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.Property<DateTime>("UploadedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("UploadedByUserId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("ClinicId");

                    b.HasIndex("ClinicalEncounterId");

                    b.HasIndex("DentalToothId");

                    b.HasIndex("UploadedByUserId");

                    b.HasIndex("Status", "UploadedAt");

                    b.HasIndex("PatientProfileId", "Status", "AcquiredOn");

                    b.ToTable("RadiographStudies", null, t =>
                        {
                            t.HasCheckConstraint("CK_RadiographStudies_Status", "\"Status\" IN ('PENDING','READY','CLEANED')");

                            t.HasCheckConstraint("CK_RadiographStudies_Type", "\"StudyType\" IN ('PERIAPICAL','BITEWING','OCCLUSAL','PANORAMIC','CEPHALOMETRIC','CBCT','OTHER')");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.SoapAddendum", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Content")
                        .IsRequired()
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("CreatedByUserId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("OriginalEntryId")
                        .HasColumnType("uuid");

                    b.Property<string>("Reason")
                        .IsRequired()
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.HasKey("Id");

                    b.HasIndex("CreatedByUserId");

                    b.HasIndex("OriginalEntryId");

                    b.ToTable("SoapAddenda", (string)null);
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.SoapNote", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Assessment")
                        .IsRequired()
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<Guid>("ClinicalEncounterId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Objective")
                        .IsRequired()
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<string>("Plan")
                        .IsRequired()
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<long>("Revision")
                        .IsConcurrencyToken()
                        .HasColumnType("bigint");

                    b.Property<DateTime?>("SignedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("SignedByUserId")
                        .HasColumnType("uuid");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<string>("Subjective")
                        .IsRequired()
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("ClinicalEncounterId")
                        .IsUnique();

                    b.HasIndex("SignedByUserId");

                    b.ToTable("SoapNotes", null, t =>
                        {
                            t.HasCheckConstraint("CK_SoapNotes_Domain", "(\"Status\"='DRAFT' AND \"SignedAt\" IS NULL AND \"SignedByUserId\" IS NULL) OR (\"Status\"='SIGNED' AND \"SignedAt\" IS NOT NULL AND \"SignedByUserId\" IS NOT NULL)");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentAnamnesis", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("ChiefComplaint")
                        .IsRequired()
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<bool?>("ColdSensitivity")
                        .HasColumnType("boolean");

                    b.Property<bool?>("HeatSensitivity")
                        .HasColumnType("boolean");

                    b.Property<string>("InitialObservations")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<bool?>("IsPainConstant")
                        .HasColumnType("boolean");

                    b.Property<int?>("PainIntensity")
                        .HasColumnType("integer");

                    b.Property<string>("PainMedicationTaken")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<string>("PainSince")
                        .IsRequired()
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<bool?>("PainWhenChewing")
                        .HasColumnType("boolean");

                    b.Property<DateTime>("RecordedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("RecordedByUserId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("TreatmentEpisodeId")
                        .HasColumnType("uuid");

                    b.Property<bool?>("WakesFromPain")
                        .HasColumnType("boolean");

                    b.HasKey("Id");

                    b.HasIndex("RecordedByUserId");

                    b.HasIndex("TreatmentEpisodeId")
                        .IsUnique();

                    b.ToTable("TreatmentAnamneses", null, t =>
                        {
                            t.HasCheckConstraint("CK_TreatmentAnamneses_Domain", "length(btrim(\"ChiefComplaint\"))>0 AND length(btrim(\"PainSince\"))>0 AND (\"PainIntensity\" IS NULL OR \"PainIntensity\" BETWEEN 0 AND 10)");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentEpisode", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime?>("CompletedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("PatientProfileId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("PrimaryDoctorProfileId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("StartedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("PatientProfileId");

                    b.HasIndex("PrimaryDoctorProfileId");

                    b.ToTable("TreatmentEpisodes", null, t =>
                        {
                            t.HasCheckConstraint("CK_TreatmentEpisodes_Domain", "\"Status\" IN ('OPEN','COMPLETED','CANCELLED') AND length(btrim(\"Title\"))>0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentFinancialAccount", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<decimal>("AgreedTotal")
                        .HasPrecision(12, 2)
                        .HasColumnType("numeric(12,2)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("TreatmentPlanId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("PatientProfileId").HasColumnType("uuid");
                    b.Property<Guid?>("ClinicId").HasColumnType("uuid");
                    b.Property<Guid?>("RecordedByUserId").HasColumnType("uuid");
                    b.Property<Guid?>("IdempotencyKey").HasColumnType("uuid");
                    b.Property<string>("Concept").HasMaxLength(200).HasColumnType("character varying(200)");
                    b.HasIndex("PatientProfileId"); b.HasIndex("ClinicId");
                    b.HasIndex("RecordedByUserId", "IdempotencyKey").IsUnique();
                    b.HasKey("Id");

                    b.HasIndex("TreatmentPlanId")
                        .IsUnique();

                    b.ToTable("TreatmentFinancialAccounts", null, t =>
                        {
                            t.HasCheckConstraint("CK_FinancialAccount_Source", "\"TreatmentPlanId\" IS NOT NULL OR (\"PatientProfileId\" IS NOT NULL AND \"ClinicId\" IS NOT NULL AND \"RecordedByUserId\" IS NOT NULL AND \"IdempotencyKey\" IS NOT NULL AND \"Concept\" IS NOT NULL AND length(btrim(\"Concept\")) > 0)");
                            t.HasCheckConstraint("CK_TreatmentFinancialAccounts_Domain", "\"AgreedTotal\">=0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentPayment", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<decimal>("Amount")
                        .HasPrecision(12, 2)
                        .HasColumnType("numeric(12,2)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("FinancialAccountId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("IdempotencyKey")
                        .HasColumnType("uuid");

                    b.Property<string>("Notes")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<DateTime>("PaidAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("PaymentMethod")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<Guid>("RecordedByUserId")
                        .HasColumnType("uuid");

                    b.Property<string>("Reference")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.HasKey("Id");

                    b.HasIndex("RecordedByUserId");

                    b.HasIndex("FinancialAccountId", "IdempotencyKey")
                        .IsUnique();

                    b.ToTable("TreatmentPayments", null, t =>
                        {
                            t.HasCheckConstraint("CK_TreatmentPayments_Domain", "\"Amount\">0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentPlan", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime?>("AcceptedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<Guid>("TreatmentEpisodeId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("TreatmentEpisodeId")
                        .IsUnique();

                    b.ToTable("TreatmentPlans", null, t =>
                        {
                            t.HasCheckConstraint("CK_TreatmentPlans_Domain", "\"Status\" IN ('DRAFT','PROPOSED','ACCEPTED','IN_PROGRESS','COMPLETED','CANCELLED') AND length(btrim(\"Title\"))>0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentPlanItem", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Description")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<int>("DisplayOrder")
                        .HasColumnType("integer");

                    b.Property<string>("ProcedureName")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<int>("Quantity")
                        .HasColumnType("integer");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<int?>("ToothNumber")
                        .HasColumnType("integer");

                    b.Property<string>("ToothSurface")
                        .HasMaxLength(8000)
                        .HasColumnType("character varying(8000)");

                    b.Property<Guid>("TreatmentPlanId")
                        .HasColumnType("uuid");

                    b.Property<decimal>("UnitPrice")
                        .HasPrecision(12, 2)
                        .HasColumnType("numeric(12,2)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("TreatmentPlanId");

                    b.ToTable("TreatmentPlanItems", null, t =>
                        {
                            t.HasCheckConstraint("CK_TreatmentPlanItems_Domain", "\"UnitPrice\">=0 AND \"Quantity\">0 AND length(btrim(\"ProcedureName\"))>0 AND \"Status\" IN ('PROPOSED','ACCEPTED','IN_PROGRESS','COMPLETED','CANCELLED')");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalAssistants.DentalAssistantProfile", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("IsActive");

                    b.HasIndex("UserId")
                        .IsUnique();

                    b.ToTable("DentalAssistantProfiles");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.DentalSurface", b =>
                {
                    b.Property<int>("Id")
                        .HasColumnType("integer");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(60)
                        .HasColumnType("character varying(60)");

                    b.Property<int>("DisplayOrder")
                        .HasColumnType("integer");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)");

                    b.HasKey("Id");

                    b.HasIndex("Code")
                        .IsUnique();

                    b.ToTable("DentalSurfaces", (string)null);

                    b.HasData(
                        new
                        {
                            Id = 1,
                            Code = "VESTIBULAR",
                            DisplayOrder = 1,
                            IsActive = true,
                            Name = "Vestibular"
                        },
                        new
                        {
                            Id = 2,
                            Code = "OCCLUSAL_INCISAL",
                            DisplayOrder = 2,
                            IsActive = true,
                            Name = "Oclusal / incisal"
                        },
                        new
                        {
                            Id = 3,
                            Code = "LINGUAL_PALATAL",
                            DisplayOrder = 3,
                            IsActive = true,
                            Name = "Lingual / palatina"
                        },
                        new
                        {
                            Id = 4,
                            Code = "MESIAL",
                            DisplayOrder = 4,
                            IsActive = true,
                            Name = "Mesial"
                        },
                        new
                        {
                            Id = 5,
                            Code = "DISTAL",
                            DisplayOrder = 5,
                            IsActive = true,
                            Name = "Distal"
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.DentalTooth", b =>
                {
                    b.Property<int>("Id")
                        .HasColumnType("integer");

                    b.Property<string>("DentitionClass")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.Property<int>("DisplayOrder")
                        .HasColumnType("integer");

                    b.Property<int>("FdiCode")
                        .HasColumnType("integer");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<int>("Quadrant")
                        .HasColumnType("integer");

                    b.Property<string>("ToothType")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.HasKey("Id");

                    b.HasIndex("FdiCode")
                        .IsUnique();

                    b.ToTable("DentalTeeth", null, t =>
                        {
                            t.HasCheckConstraint("CK_DentalTeeth_Fdi", "\"FdiCode\" = \"Quadrant\"*10 + \"FdiCode\"%10 AND ((\"DentitionClass\"='PERMANENT' AND \"Quadrant\" BETWEEN 1 AND 4 AND \"FdiCode\"%10 BETWEEN 1 AND 8) OR (\"DentitionClass\"='PRIMARY' AND \"Quadrant\" BETWEEN 5 AND 8 AND \"FdiCode\"%10 BETWEEN 1 AND 5)) AND \"ToothType\" IN ('INCISOR','CANINE','PREMOLAR','MOLAR')");
                        });

                    b.HasData(
                        new
                        {
                            Id = 18,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 1,
                            FdiCode = 18,
                            IsActive = true,
                            Quadrant = 1,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 17,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 2,
                            FdiCode = 17,
                            IsActive = true,
                            Quadrant = 1,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 16,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 3,
                            FdiCode = 16,
                            IsActive = true,
                            Quadrant = 1,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 15,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 4,
                            FdiCode = 15,
                            IsActive = true,
                            Quadrant = 1,
                            ToothType = "PREMOLAR"
                        },
                        new
                        {
                            Id = 14,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 5,
                            FdiCode = 14,
                            IsActive = true,
                            Quadrant = 1,
                            ToothType = "PREMOLAR"
                        },
                        new
                        {
                            Id = 13,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 6,
                            FdiCode = 13,
                            IsActive = true,
                            Quadrant = 1,
                            ToothType = "CANINE"
                        },
                        new
                        {
                            Id = 12,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 7,
                            FdiCode = 12,
                            IsActive = true,
                            Quadrant = 1,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 11,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 8,
                            FdiCode = 11,
                            IsActive = true,
                            Quadrant = 1,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 21,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 9,
                            FdiCode = 21,
                            IsActive = true,
                            Quadrant = 2,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 22,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 10,
                            FdiCode = 22,
                            IsActive = true,
                            Quadrant = 2,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 23,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 11,
                            FdiCode = 23,
                            IsActive = true,
                            Quadrant = 2,
                            ToothType = "CANINE"
                        },
                        new
                        {
                            Id = 24,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 12,
                            FdiCode = 24,
                            IsActive = true,
                            Quadrant = 2,
                            ToothType = "PREMOLAR"
                        },
                        new
                        {
                            Id = 25,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 13,
                            FdiCode = 25,
                            IsActive = true,
                            Quadrant = 2,
                            ToothType = "PREMOLAR"
                        },
                        new
                        {
                            Id = 26,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 14,
                            FdiCode = 26,
                            IsActive = true,
                            Quadrant = 2,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 27,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 15,
                            FdiCode = 27,
                            IsActive = true,
                            Quadrant = 2,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 28,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 16,
                            FdiCode = 28,
                            IsActive = true,
                            Quadrant = 2,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 48,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 17,
                            FdiCode = 48,
                            IsActive = true,
                            Quadrant = 4,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 47,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 18,
                            FdiCode = 47,
                            IsActive = true,
                            Quadrant = 4,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 46,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 19,
                            FdiCode = 46,
                            IsActive = true,
                            Quadrant = 4,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 45,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 20,
                            FdiCode = 45,
                            IsActive = true,
                            Quadrant = 4,
                            ToothType = "PREMOLAR"
                        },
                        new
                        {
                            Id = 44,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 21,
                            FdiCode = 44,
                            IsActive = true,
                            Quadrant = 4,
                            ToothType = "PREMOLAR"
                        },
                        new
                        {
                            Id = 43,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 22,
                            FdiCode = 43,
                            IsActive = true,
                            Quadrant = 4,
                            ToothType = "CANINE"
                        },
                        new
                        {
                            Id = 42,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 23,
                            FdiCode = 42,
                            IsActive = true,
                            Quadrant = 4,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 41,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 24,
                            FdiCode = 41,
                            IsActive = true,
                            Quadrant = 4,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 31,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 25,
                            FdiCode = 31,
                            IsActive = true,
                            Quadrant = 3,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 32,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 26,
                            FdiCode = 32,
                            IsActive = true,
                            Quadrant = 3,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 33,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 27,
                            FdiCode = 33,
                            IsActive = true,
                            Quadrant = 3,
                            ToothType = "CANINE"
                        },
                        new
                        {
                            Id = 34,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 28,
                            FdiCode = 34,
                            IsActive = true,
                            Quadrant = 3,
                            ToothType = "PREMOLAR"
                        },
                        new
                        {
                            Id = 35,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 29,
                            FdiCode = 35,
                            IsActive = true,
                            Quadrant = 3,
                            ToothType = "PREMOLAR"
                        },
                        new
                        {
                            Id = 36,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 30,
                            FdiCode = 36,
                            IsActive = true,
                            Quadrant = 3,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 37,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 31,
                            FdiCode = 37,
                            IsActive = true,
                            Quadrant = 3,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 38,
                            DentitionClass = "PERMANENT",
                            DisplayOrder = 32,
                            FdiCode = 38,
                            IsActive = true,
                            Quadrant = 3,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 55,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 33,
                            FdiCode = 55,
                            IsActive = true,
                            Quadrant = 5,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 54,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 34,
                            FdiCode = 54,
                            IsActive = true,
                            Quadrant = 5,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 53,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 35,
                            FdiCode = 53,
                            IsActive = true,
                            Quadrant = 5,
                            ToothType = "CANINE"
                        },
                        new
                        {
                            Id = 52,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 36,
                            FdiCode = 52,
                            IsActive = true,
                            Quadrant = 5,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 51,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 37,
                            FdiCode = 51,
                            IsActive = true,
                            Quadrant = 5,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 61,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 38,
                            FdiCode = 61,
                            IsActive = true,
                            Quadrant = 6,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 62,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 39,
                            FdiCode = 62,
                            IsActive = true,
                            Quadrant = 6,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 63,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 40,
                            FdiCode = 63,
                            IsActive = true,
                            Quadrant = 6,
                            ToothType = "CANINE"
                        },
                        new
                        {
                            Id = 64,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 41,
                            FdiCode = 64,
                            IsActive = true,
                            Quadrant = 6,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 65,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 42,
                            FdiCode = 65,
                            IsActive = true,
                            Quadrant = 6,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 85,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 43,
                            FdiCode = 85,
                            IsActive = true,
                            Quadrant = 8,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 84,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 44,
                            FdiCode = 84,
                            IsActive = true,
                            Quadrant = 8,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 83,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 45,
                            FdiCode = 83,
                            IsActive = true,
                            Quadrant = 8,
                            ToothType = "CANINE"
                        },
                        new
                        {
                            Id = 82,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 46,
                            FdiCode = 82,
                            IsActive = true,
                            Quadrant = 8,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 81,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 47,
                            FdiCode = 81,
                            IsActive = true,
                            Quadrant = 8,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 71,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 48,
                            FdiCode = 71,
                            IsActive = true,
                            Quadrant = 7,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 72,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 49,
                            FdiCode = 72,
                            IsActive = true,
                            Quadrant = 7,
                            ToothType = "INCISOR"
                        },
                        new
                        {
                            Id = 73,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 50,
                            FdiCode = 73,
                            IsActive = true,
                            Quadrant = 7,
                            ToothType = "CANINE"
                        },
                        new
                        {
                            Id = 74,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 51,
                            FdiCode = 74,
                            IsActive = true,
                            Quadrant = 7,
                            ToothType = "MOLAR"
                        },
                        new
                        {
                            Id = 75,
                            DentitionClass = "PRIMARY",
                            DisplayOrder = 52,
                            FdiCode = 75,
                            IsActive = true,
                            Quadrant = 7,
                            ToothType = "MOLAR"
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.OdontogramExam", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("ClinicalDate")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("ClinicalEncounterId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("CreatedByDoctorProfileId")
                        .HasColumnType("uuid");

                    b.Property<string>("DentitionMode")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.Property<DateTime?>("FinalizedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("FinalizedByDoctorProfileId")
                        .HasColumnType("uuid");

                    b.Property<string>("GeneralNotes")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("PatientProfileId")
                        .HasColumnType("uuid");

                    b.Property<Guid?>("PreviousExamId")
                        .HasColumnType("uuid");

                    b.Property<int>("Revision")
                        .IsConcurrencyToken()
                        .HasColumnType("integer");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("ClinicalEncounterId");

                    b.HasIndex("CreatedByDoctorProfileId");

                    b.HasIndex("FinalizedByDoctorProfileId");

                    b.HasIndex("PatientProfileId")
                        .IsUnique()
                        .HasFilter("\"Status\" = 'DRAFT'");

                    b.HasIndex("PreviousExamId")
                        .IsUnique()
                        .HasFilter("\"PreviousExamId\" IS NOT NULL");

                    b.HasIndex("PatientProfileId", "ClinicalDate");

                    b.ToTable("OdontogramExams", null, t =>
                        {
                            t.HasCheckConstraint("CK_OdontogramExams_Finalized", "(\"Status\"='DRAFT' AND \"FinalizedAt\" IS NULL AND \"FinalizedByDoctorProfileId\" IS NULL) OR (\"Status\"='FINALIZED' AND \"FinalizedAt\" IS NOT NULL AND \"FinalizedByDoctorProfileId\" IS NOT NULL)");

                            t.HasCheckConstraint("CK_OdontogramExams_Previous", "\"PreviousExamId\" IS NULL OR \"PreviousExamId\" <> \"Id\"");

                            t.HasCheckConstraint("CK_OdontogramExams_State", "\"Status\" IN ('DRAFT','FINALIZED') AND \"DentitionMode\" IN ('PERMANENT','PRIMARY','MIXED') AND \"Revision\" >= 0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.OdontogramFinding", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("DentalToothId")
                        .HasColumnType("integer");

                    b.Property<int>("FindingTypeId")
                        .HasColumnType("integer");

                    b.Property<string>("Observation")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("OdontogramExamId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("DentalToothId");

                    b.HasIndex("FindingTypeId");

                    b.HasIndex("OdontogramExamId");

                    b.ToTable("OdontogramFindings", (string)null);
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.OdontogramFindingSurface", b =>
                {
                    b.Property<Guid>("OdontogramFindingId")
                        .HasColumnType("uuid");

                    b.Property<int>("DentalSurfaceId")
                        .HasColumnType("integer");

                    b.HasKey("OdontogramFindingId", "DentalSurfaceId");

                    b.HasIndex("DentalSurfaceId");

                    b.ToTable("OdontogramFindingSurfaces", (string)null);
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.OdontogramFindingType", b =>
                {
                    b.Property<int>("Id")
                        .HasColumnType("integer");

                    b.Property<bool>("AppliesToSurface")
                        .HasColumnType("boolean");

                    b.Property<bool>("AppliesToWholeTooth")
                        .HasColumnType("boolean");

                    b.Property<string>("Category")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(60)
                        .HasColumnType("character varying(60)");

                    b.Property<int>("DisplayOrder")
                        .HasColumnType("integer");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)");

                    b.HasKey("Id");

                    b.HasIndex("Code")
                        .IsUnique();

                    b.ToTable("OdontogramFindingTypes", null, t =>
                        {
                            t.HasCheckConstraint("CK_FindingType_Scope", "\"AppliesToSurface\" OR \"AppliesToWholeTooth\"");
                        });

                    b.HasData(
                        new
                        {
                            Id = 1,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = false,
                            Category = "CONDITION",
                            Code = "ABFRACTION",
                            DisplayOrder = 1,
                            IsActive = true,
                            Name = "Abfraccion"
                        },
                        new
                        {
                            Id = 2,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = false,
                            Category = "CONDITION",
                            Code = "CERVICAL_ABRASION",
                            DisplayOrder = 2,
                            IsActive = true,
                            Name = "Abrasion cervical"
                        },
                        new
                        {
                            Id = 3,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = false,
                            Category = "CONDITION",
                            Code = "CARIES",
                            DisplayOrder = 3,
                            IsActive = true,
                            Name = "Caries"
                        },
                        new
                        {
                            Id = 4,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = false,
                            Category = "RESTORATION",
                            Code = "AMALGAM_ADAPTED",
                            DisplayOrder = 4,
                            IsActive = true,
                            Name = "Amalgama adaptada"
                        },
                        new
                        {
                            Id = 5,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = false,
                            Category = "RESTORATION",
                            Code = "AMALGAM_MALADAPTED",
                            DisplayOrder = 5,
                            IsActive = true,
                            Name = "Amalgama desadaptada"
                        },
                        new
                        {
                            Id = 6,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = true,
                            Category = "RESTORATION",
                            Code = "VENEER_ADAPTED",
                            DisplayOrder = 6,
                            IsActive = true,
                            Name = "Carilla adaptada"
                        },
                        new
                        {
                            Id = 7,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = true,
                            Category = "RESTORATION",
                            Code = "VENEER_MALADAPTED",
                            DisplayOrder = 7,
                            IsActive = true,
                            Name = "Carilla desadaptada"
                        },
                        new
                        {
                            Id = 8,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "RESTORATION",
                            Code = "CROWN_ADAPTED",
                            DisplayOrder = 8,
                            IsActive = true,
                            Name = "Corona adaptada"
                        },
                        new
                        {
                            Id = 9,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "RESTORATION",
                            Code = "CROWN_MALADAPTED",
                            DisplayOrder = 9,
                            IsActive = true,
                            Name = "Corona desadaptada"
                        },
                        new
                        {
                            Id = 10,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "HEALTHY",
                            DisplayOrder = 10,
                            IsActive = true,
                            Name = "Sano"
                        },
                        new
                        {
                            Id = 11,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "MISSING_TOOTH",
                            DisplayOrder = 11,
                            IsActive = true,
                            Name = "Diente ausente"
                        },
                        new
                        {
                            Id = 12,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "IMPACTED_TOOTH",
                            DisplayOrder = 12,
                            IsActive = true,
                            Name = "Diente retenido"
                        },
                        new
                        {
                            Id = 13,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "PARTIALLY_ERUPTED",
                            DisplayOrder = 13,
                            IsActive = true,
                            Name = "Parcialmente erupcionado"
                        },
                        new
                        {
                            Id = 14,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "WITHOUT_ANTAGONIST",
                            DisplayOrder = 14,
                            IsActive = true,
                            Name = "Sin antagonista"
                        },
                        new
                        {
                            Id = 15,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "EXTRACTION_INDICATED",
                            DisplayOrder = 15,
                            IsActive = true,
                            Name = "Extraccion indicada"
                        },
                        new
                        {
                            Id = 16,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "FRACTURE",
                            DisplayOrder = 16,
                            IsActive = true,
                            Name = "Fractura"
                        },
                        new
                        {
                            Id = 17,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "RESTORATION",
                            Code = "IMPLANT_ADAPTED",
                            DisplayOrder = 17,
                            IsActive = true,
                            Name = "Implante adaptado"
                        },
                        new
                        {
                            Id = 18,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "RESTORATION",
                            Code = "IMPLANT_MALADAPTED",
                            DisplayOrder = 18,
                            IsActive = true,
                            Name = "Implante desadaptado"
                        },
                        new
                        {
                            Id = 19,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "PERIAPICAL_LESION",
                            DisplayOrder = 19,
                            IsActive = true,
                            Name = "Lesion periapical"
                        },
                        new
                        {
                            Id = 20,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = false,
                            Category = "CONDITION",
                            Code = "STAIN",
                            DisplayOrder = 20,
                            IsActive = true,
                            Name = "Mancha"
                        },
                        new
                        {
                            Id = 21,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "ENDODONTIC_GOOD",
                            DisplayOrder = 21,
                            IsActive = true,
                            Name = "Endodoncia en buen estado"
                        },
                        new
                        {
                            Id = 22,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "ENDODONTIC_INDICATED",
                            DisplayOrder = 22,
                            IsActive = true,
                            Name = "Endodoncia indicada"
                        },
                        new
                        {
                            Id = 23,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "ENDODONTIC_POOR",
                            DisplayOrder = 23,
                            IsActive = true,
                            Name = "Endodoncia deficiente"
                        },
                        new
                        {
                            Id = 24,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "RESTORATION",
                            Code = "INTRARADICULAR_RESTORATION_ADAPTED",
                            DisplayOrder = 24,
                            IsActive = true,
                            Name = "Restauracion intrarradicular adaptada"
                        },
                        new
                        {
                            Id = 25,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "RESTORATION",
                            Code = "INTRARADICULAR_RESTORATION_MALADAPTED",
                            DisplayOrder = 25,
                            IsActive = true,
                            Name = "Restauracion intrarradicular desadaptada"
                        },
                        new
                        {
                            Id = 26,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "RESTORATION",
                            Code = "PONTIC",
                            DisplayOrder = 26,
                            IsActive = true,
                            Name = "Pontico"
                        },
                        new
                        {
                            Id = 27,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "RESTORATION",
                            Code = "PROVISIONAL_ADAPTED",
                            DisplayOrder = 27,
                            IsActive = true,
                            Name = "Provisional adaptado"
                        },
                        new
                        {
                            Id = 28,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "RESTORATION",
                            Code = "PROVISIONAL_MALADAPTED",
                            DisplayOrder = 28,
                            IsActive = true,
                            Name = "Provisional desadaptado"
                        },
                        new
                        {
                            Id = 29,
                            AppliesToSurface = false,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "ROOT_REMAINS",
                            DisplayOrder = 29,
                            IsActive = true,
                            Name = "Restos radiculares"
                        },
                        new
                        {
                            Id = 30,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = false,
                            Category = "RESTORATION",
                            Code = "SEALANT_ADAPTED",
                            DisplayOrder = 30,
                            IsActive = true,
                            Name = "Sellante adaptado"
                        },
                        new
                        {
                            Id = 31,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = false,
                            Category = "RESTORATION",
                            Code = "SEALANT_MALADAPTED",
                            DisplayOrder = 31,
                            IsActive = true,
                            Name = "Sellante desadaptado"
                        },
                        new
                        {
                            Id = 32,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = false,
                            Category = "CONDITION",
                            Code = "EROSION",
                            DisplayOrder = 32,
                            IsActive = true,
                            Name = "Erosion"
                        },
                        new
                        {
                            Id = 33,
                            AppliesToSurface = true,
                            AppliesToWholeTooth = true,
                            Category = "CONDITION",
                            Code = "OTHER",
                            DisplayOrder = 33,
                            IsActive = true,
                            Name = "Otro hallazgo"
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalExam", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("ClinicalDate")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("ClinicalEncounterId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("CreatedByDoctorProfileId")
                        .HasColumnType("uuid");

                    b.Property<string>("DentitionMode")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.Property<DateTime?>("FinalizedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("FinalizedByDoctorProfileId")
                        .HasColumnType("uuid");

                    b.Property<string>("GeneralNotes")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("PatientProfileId")
                        .HasColumnType("uuid");

                    b.Property<Guid?>("PreviousExamId")
                        .HasColumnType("uuid");

                    b.Property<int>("Revision")
                        .IsConcurrencyToken()
                        .HasColumnType("integer");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("ClinicalEncounterId");

                    b.HasIndex("CreatedByDoctorProfileId");

                    b.HasIndex("FinalizedByDoctorProfileId");

                    b.HasIndex("PatientProfileId")
                        .IsUnique()
                        .HasFilter("\"Status\" = 'DRAFT'");

                    b.HasIndex("PreviousExamId")
                        .IsUnique()
                        .HasFilter("\"PreviousExamId\" IS NOT NULL");

                    b.HasIndex("PatientProfileId", "ClinicalDate");

                    b.ToTable("PeriodontalExams", null, t =>
                        {
                            t.HasCheckConstraint("CK_PeriodontalExams_Finalized", "(\"Status\"='DRAFT' AND \"FinalizedAt\" IS NULL AND \"FinalizedByDoctorProfileId\" IS NULL) OR (\"Status\"='FINALIZED' AND \"FinalizedAt\" IS NOT NULL AND \"FinalizedByDoctorProfileId\" IS NOT NULL)");

                            t.HasCheckConstraint("CK_PeriodontalExams_Previous", "\"PreviousExamId\" IS NULL OR \"PreviousExamId\" <> \"Id\"");

                            t.HasCheckConstraint("CK_PeriodontalExams_State", "\"Status\" IN ('DRAFT','FINALIZED') AND \"DentitionMode\" IN ('PERMANENT','PRIMARY','MIXED') AND \"Revision\" >= 0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalFurcationAssessment", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("DentalToothId")
                        .HasColumnType("integer");

                    b.Property<int>("Grade")
                        .HasColumnType("integer");

                    b.Property<string>("Location")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<string>("Observation")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("PeriodontalExamId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("DentalToothId");

                    b.HasIndex("PeriodontalExamId", "DentalToothId", "Location")
                        .IsUnique();

                    b.ToTable("PeriodontalFurcationAssessments", null, t =>
                        {
                            t.HasCheckConstraint("CK_PeriodontalFurcation_Range", "\"Grade\" BETWEEN 0 AND 3 AND \"Location\" IN ('BUCCAL','LINGUAL_PALATAL','MESIAL','DISTAL')");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalSite", b =>
                {
                    b.Property<int>("Id")
                        .HasColumnType("integer");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(60)
                        .HasColumnType("character varying(60)");

                    b.Property<int>("DisplayOrder")
                        .HasColumnType("integer");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)");

                    b.Property<string>("SurfaceGroup")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.HasKey("Id");

                    b.HasIndex("Code")
                        .IsUnique();

                    b.ToTable("PeriodontalSites", (string)null);

                    b.HasData(
                        new
                        {
                            Id = 1,
                            Code = "MB",
                            DisplayOrder = 1,
                            IsActive = true,
                            Name = "Mesiovestibular",
                            SurfaceGroup = "VESTIBULAR"
                        },
                        new
                        {
                            Id = 2,
                            Code = "B",
                            DisplayOrder = 2,
                            IsActive = true,
                            Name = "Vestibular",
                            SurfaceGroup = "VESTIBULAR"
                        },
                        new
                        {
                            Id = 3,
                            Code = "DB",
                            DisplayOrder = 3,
                            IsActive = true,
                            Name = "Distovestibular",
                            SurfaceGroup = "VESTIBULAR"
                        },
                        new
                        {
                            Id = 4,
                            Code = "ML",
                            DisplayOrder = 4,
                            IsActive = true,
                            Name = "Mesiolingual / mesiopalatino",
                            SurfaceGroup = "LINGUAL_PALATAL"
                        },
                        new
                        {
                            Id = 5,
                            Code = "L",
                            DisplayOrder = 5,
                            IsActive = true,
                            Name = "Lingual / palatino",
                            SurfaceGroup = "LINGUAL_PALATAL"
                        },
                        new
                        {
                            Id = 6,
                            Code = "DL",
                            DisplayOrder = 6,
                            IsActive = true,
                            Name = "Distolingual / distopalatino",
                            SurfaceGroup = "LINGUAL_PALATAL"
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalSiteMeasurement", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<bool>("BleedingOnProbing")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("boolean")
                        .HasDefaultValue(false);

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("DentalToothId")
                        .HasColumnType("integer");

                    b.Property<decimal?>("GingivalMarginMm")
                        .HasPrecision(4, 1)
                        .HasColumnType("numeric(4,1)");

                    b.Property<string>("Observation")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("PeriodontalExamId")
                        .HasColumnType("uuid");

                    b.Property<int>("PeriodontalSiteId")
                        .HasColumnType("integer");

                    b.Property<bool>("Plaque")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("boolean")
                        .HasDefaultValue(false);

                    b.Property<decimal?>("ProbingDepthMm")
                        .HasPrecision(4, 1)
                        .HasColumnType("numeric(4,1)");

                    b.Property<bool>("Suppuration")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("boolean")
                        .HasDefaultValue(false);

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("DentalToothId");

                    b.HasIndex("PeriodontalSiteId");

                    b.HasIndex("PeriodontalExamId", "DentalToothId", "PeriodontalSiteId")
                        .IsUnique();

                    b.ToTable("PeriodontalSiteMeasurements", null, t =>
                        {
                            t.HasCheckConstraint("CK_PeriodontalMeasurement_Range", "(\"ProbingDepthMm\" IS NULL OR \"ProbingDepthMm\" BETWEEN 0 AND 15) AND (\"GingivalMarginMm\" IS NULL OR \"GingivalMarginMm\" BETWEEN -10 AND 20)");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalToothAssessment", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("DentalToothId")
                        .HasColumnType("integer");

                    b.Property<int?>("MobilityGrade")
                        .HasColumnType("integer");

                    b.Property<string>("Observation")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("PeriodontalExamId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("DentalToothId");

                    b.HasIndex("PeriodontalExamId", "DentalToothId")
                        .IsUnique();

                    b.ToTable("PeriodontalToothAssessments", null, t =>
                        {
                            t.HasCheckConstraint("CK_PeriodontalMobility_Range", "\"MobilityGrade\" IS NULL OR \"MobilityGrade\" BETWEEN 0 AND 3");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.AuditLog", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Action")
                        .IsRequired()
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Entity")
                        .IsRequired()
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)");

                    b.Property<Guid?>("EntityId")
                        .HasColumnType("uuid");

                    b.Property<string>("IpAddress")
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<string>("MetadataJson")
                        .HasColumnType("jsonb");

                    b.Property<string>("UserAgent")
                        .HasMaxLength(512)
                        .HasColumnType("character varying(512)");

                    b.Property<Guid?>("UserId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("Action");

                    b.HasIndex("CreatedAt");

                    b.HasIndex("UserId");

                    b.HasIndex("Entity", "EntityId");

                    b.ToTable("AuditLogs");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.Permission", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Description")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)");

                    b.Property<string>("Module")
                        .IsRequired()
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)");

                    b.HasKey("Id");

                    b.HasIndex("Code")
                        .IsUnique();

                    b.HasIndex("Module");

                    b.ToTable("Permissions");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.RefreshToken", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("CreatedByIp")
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<DateTime>("ExpiresAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<bool>("PatientOnly")
                        .HasColumnType("boolean");

                    b.Property<Guid?>("ReplacedByTokenId")
                        .HasColumnType("uuid");

                    b.Property<DateTime?>("RevokedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("RevokedByIp")
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<string>("TokenHash")
                        .IsRequired()
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("ExpiresAt");

                    b.HasIndex("ReplacedByTokenId");

                    b.HasIndex("TokenHash")
                        .IsUnique();

                    b.HasIndex("UserId");

                    b.ToTable("RefreshTokens", null, t =>
                        {
                            t.HasCheckConstraint("CK_RefreshTokens_Expiry", "\"ExpiresAt\" > \"CreatedAt\"");

                            t.HasCheckConstraint("CK_RefreshTokens_Hash", "length(\"TokenHash\") = 64");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.Role", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Description")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<bool>("IsSystem")
                        .HasColumnType("boolean");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("Code")
                        .IsUnique();

                    b.HasIndex("Name")
                        .IsUnique();

                    b.ToTable("Roles", null, t =>
                        {
                            t.HasCheckConstraint("CK_Roles_Code", "\"Code\" ~ '^[A-Z][A-Z0-9_]*$'");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.RolePermission", b =>
                {
                    b.Property<Guid>("RoleId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("PermissionId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("AssignedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("RoleId", "PermissionId");

                    b.HasIndex("PermissionId");

                    b.ToTable("RolePermissions");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.User", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Address")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)");

                    b.Property<DateOnly?>("BirthDate")
                        .HasColumnType("date");

                    b.Property<bool>("CanLogin")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("boolean")
                        .HasDefaultValue(true);

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("DocumentCountryCode")
                        .HasMaxLength(2)
                        .HasColumnType("character varying(2)");

                    b.Property<string>("DocumentNumber")
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<string>("DocumentType")
                        .HasMaxLength(8)
                        .HasColumnType("character varying(8)");

                    b.Property<string>("Email")
                        .HasMaxLength(254)
                        .HasColumnType("character varying(254)");

                    b.Property<bool>("EmailVerified")
                        .HasColumnType("boolean");

                    b.Property<string>("FirstName")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<string>("Gender")
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<bool>("IsActive")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("boolean")
                        .HasDefaultValue(true);

                    b.Property<DateTime?>("LastLoginAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("LastName")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<string>("PasswordHash")
                        .HasMaxLength(1024)
                        .HasColumnType("character varying(1024)");

                    b.Property<string>("Phone")
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("Email")
                        .IsUnique()
                        .HasFilter("\"Email\" IS NOT NULL");

                    b.HasIndex("LastName");

                    b.HasIndex("DocumentType", "DocumentCountryCode", "DocumentNumber")
                        .IsUnique()
                        .HasDatabaseName("IX_Users_IdentityDocument")
                        .HasFilter("\"DocumentNumber\" IS NOT NULL");

                    b.ToTable("Users", null, t =>
                        {
                            t.HasCheckConstraint("CK_Users_EmailNormalized", "\"Email\" = lower(btrim(\"Email\")) AND length(\"Email\") > 3");

                            t.HasCheckConstraint("CK_Users_IdentityDocument", "(\"DocumentType\" IS NULL AND \"DocumentNumber\" IS NULL AND \"DocumentCountryCode\" IS NULL) OR (\"DocumentType\" IS NOT NULL AND \"DocumentType\" IN ('CI', 'PASSPORT') AND \"DocumentNumber\" IS NOT NULL AND length(btrim(\"DocumentNumber\")) > 0 AND \"DocumentNumber\" = upper(btrim(\"DocumentNumber\")) AND \"DocumentCountryCode\" IS NOT NULL AND \"DocumentCountryCode\" ~ '^[A-Z]{2}$' AND (\"DocumentType\" <> 'CI' OR \"DocumentCountryCode\" = 'BO'))");

                            t.HasCheckConstraint("CK_Users_Login", "(NOT \"CanLogin\" AND \"PasswordHash\" IS NULL) OR (\"CanLogin\" AND \"Email\" IS NOT NULL AND (\"PasswordHash\" IS NULL OR length(\"PasswordHash\") > 0))");

                            t.HasCheckConstraint("CK_Users_Names", "length(btrim(\"FirstName\")) > 0 AND length(\"LastName\") >= 0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.UserExternalLogin", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Provider")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<string>("ProviderEmail")
                        .IsRequired()
                        .HasMaxLength(254)
                        .HasColumnType("character varying(254)");

                    b.Property<string>("ProviderSubject")
                        .IsRequired()
                        .HasMaxLength(255)
                        .HasColumnType("character varying(255)");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("Provider", "ProviderSubject")
                        .IsUnique();

                    b.HasIndex("UserId", "Provider")
                        .IsUnique();

                    b.ToTable("UserExternalLogins", null, t =>
                        {
                            t.HasCheckConstraint("CK_UserExternalLogins_Provider", "\"Provider\" = 'GOOGLE'");

                            t.HasCheckConstraint("CK_UserExternalLogins_Subject", "length(btrim(\"ProviderSubject\")) > 0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.UserProfilePhoto", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<long>("FileSizeBytes")
                        .HasColumnType("bigint");

                    b.Property<int>("Height")
                        .HasColumnType("integer");

                    b.Property<byte[]>("ImageData")
                        .IsRequired()
                        .HasColumnType("bytea");

                    b.Property<string>("MimeType")
                        .IsRequired()
                        .HasMaxLength(32)
                        .HasColumnType("character varying(32)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.Property<int>("Width")
                        .HasColumnType("integer");

                    b.HasKey("Id");

                    b.HasIndex("UserId")
                        .IsUnique();

                    b.ToTable("UserProfilePhotos", null, t =>
                        {
                            t.HasCheckConstraint("CK_UserProfilePhotos_Dimensions", "\"Width\" = 1080 AND \"Height\" = 1350");

                            t.HasCheckConstraint("CK_UserProfilePhotos_Size", "\"FileSizeBytes\" > 0 AND \"FileSizeBytes\" <= 5242880 AND octet_length(\"ImageData\") = \"FileSizeBytes\"");

                            t.HasCheckConstraint("CK_UserProfilePhotos_Type", "\"MimeType\" IN ('image/png','image/jpeg','image/webp')");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.UserRole", b =>
                {
                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("RoleId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("AssignedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("AssignedByUserId")
                        .HasColumnType("uuid");

                    b.HasKey("UserId", "RoleId");

                    b.HasIndex("AssignedByUserId");

                    b.HasIndex("RoleId");

                    b.ToTable("UserRoles");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryCategory", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Description")
                        .HasMaxLength(1000)
                        .HasColumnType("character varying(1000)");

                    b.Property<int>("DisplayOrder")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasDefaultValue(0);

                    b.Property<bool>("IsActive")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("boolean")
                        .HasDefaultValue(true);

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("Code")
                        .IsUnique();

                    b.ToTable("InventoryCategories", (string)null);

                    b.HasData(
                        new
                        {
                            Id = new Guid("82000000-0000-0000-0000-000000000001"),
                            Code = "ANESTHESIA",
                            CreatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc),
                            DisplayOrder = 0,
                            IsActive = true,
                            Name = "Anestesia",
                            UpdatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = new Guid("82000000-0000-0000-0000-000000000002"),
                            Code = "RESTORATIVE",
                            CreatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc),
                            DisplayOrder = 1,
                            IsActive = true,
                            Name = "Restauración",
                            UpdatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = new Guid("82000000-0000-0000-0000-000000000003"),
                            Code = "ENDODONTICS",
                            CreatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc),
                            DisplayOrder = 2,
                            IsActive = true,
                            Name = "Endodoncia",
                            UpdatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = new Guid("82000000-0000-0000-0000-000000000004"),
                            Code = "PERIODONTICS",
                            CreatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc),
                            DisplayOrder = 3,
                            IsActive = true,
                            Name = "Periodoncia",
                            UpdatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = new Guid("82000000-0000-0000-0000-000000000005"),
                            Code = "ORTHODONTICS",
                            CreatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc),
                            DisplayOrder = 4,
                            IsActive = true,
                            Name = "Ortodoncia",
                            UpdatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = new Guid("82000000-0000-0000-0000-000000000006"),
                            Code = "PROTECTION",
                            CreatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc),
                            DisplayOrder = 5,
                            IsActive = true,
                            Name = "Protección",
                            UpdatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = new Guid("82000000-0000-0000-0000-000000000007"),
                            Code = "DISINFECTION",
                            CreatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc),
                            DisplayOrder = 6,
                            IsActive = true,
                            Name = "Desinfección",
                            UpdatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = new Guid("82000000-0000-0000-0000-000000000008"),
                            Code = "INSTRUMENTS",
                            CreatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc),
                            DisplayOrder = 7,
                            IsActive = true,
                            Name = "Instrumental",
                            UpdatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = new Guid("82000000-0000-0000-0000-000000000009"),
                            Code = "IMPRESSION",
                            CreatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc),
                            DisplayOrder = 8,
                            IsActive = true,
                            Name = "Impresión",
                            UpdatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = new Guid("82000000-0000-0000-0000-000000000010"),
                            Code = "SURGERY",
                            CreatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc),
                            DisplayOrder = 9,
                            IsActive = true,
                            Name = "Cirugía",
                            UpdatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc)
                        },
                        new
                        {
                            Id = new Guid("82000000-0000-0000-0000-000000000011"),
                            Code = "GENERAL",
                            CreatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc),
                            DisplayOrder = 10,
                            IsActive = true,
                            Name = "General",
                            UpdatedAt = new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc)
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryItem", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("CategoryId")
                        .HasColumnType("uuid");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Description")
                        .HasMaxLength(1000)
                        .HasColumnType("character varying(1000)");

                    b.Property<bool>("IsActive")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("boolean")
                        .HasDefaultValue(true);

                    b.Property<decimal>("MinimumStock")
                        .ValueGeneratedOnAdd()
                        .HasPrecision(14, 3)
                        .HasColumnType("numeric(14,3)")
                        .HasDefaultValue(0m);

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)");

                    b.Property<string>("PackageUnit")
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.Property<bool>("TracksExpiration")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("boolean")
                        .HasDefaultValue(false);

                    b.Property<bool>("TracksLots")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("boolean")
                        .HasDefaultValue(false);

                    b.Property<string>("Unit")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.Property<decimal?>("UnitsPerPackage")
                        .HasPrecision(14, 3)
                        .HasColumnType("numeric(14,3)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("CategoryId");

                    b.HasIndex("Code")
                        .IsUnique();

                    b.ToTable("InventoryItems", null, t =>
                        {
                            t.HasCheckConstraint("CK_InventoryItems_Minimum", "\"MinimumStock\" >= 0");

                            t.HasCheckConstraint("CK_InventoryItems_Package", "(\"PackageUnit\" IS NULL AND \"UnitsPerPackage\" IS NULL) OR (\"PackageUnit\" IS NOT NULL AND \"PackageUnit\" IN ('UNIT','BOX','PACKAGE','BOTTLE','SYRINGE','ROLL','PAIR','KIT','BAG','TUBE') AND \"UnitsPerPackage\" IS NOT NULL AND \"UnitsPerPackage\" > 0)");

                            t.HasCheckConstraint("CK_InventoryItems_Tracking", "NOT \"TracksExpiration\" OR \"TracksLots\"");

                            t.HasCheckConstraint("CK_InventoryItems_Unit", "\"Unit\" IN ('UNIT','BOX','PACKAGE','BOTTLE','SYRINGE','ROLL','PAIR','KIT','BAG','TUBE')");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryLot", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("BatchNumber")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateOnly?>("ExpirationDate")
                        .HasColumnType("date");

                    b.Property<Guid>("InventoryItemId")
                        .HasColumnType("uuid");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<DateOnly?>("ManufacturedAt")
                        .HasColumnType("date");

                    b.Property<DateTime>("ReceivedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("SupplierName")
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("ExpirationDate");

                    b.HasIndex("InventoryItemId", "BatchNumber")
                        .IsUnique();

                    b.ToTable("InventoryLots", null, t =>
                        {
                            t.HasCheckConstraint("CK_InventoryLots_Dates", "\"ManufacturedAt\" IS NULL OR \"ExpirationDate\" IS NULL OR \"ManufacturedAt\" <= \"ExpirationDate\"");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryLotStock", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("CenterId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("InventoryLotId")
                        .HasColumnType("uuid");

                    b.Property<decimal>("QuantityOnHand")
                        .HasPrecision(14, 3)
                        .HasColumnType("numeric(14,3)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("CenterId");

                    b.HasIndex("InventoryLotId", "CenterId")
                        .IsUnique();

                    b.ToTable("InventoryLotStocks", null, t =>
                        {
                            t.HasCheckConstraint("CK_InventoryLotStocks_NonNegative", "\"QuantityOnHand\" >= 0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryMovement", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("AdjustmentDirection")
                        .HasMaxLength(10)
                        .HasColumnType("character varying(10)");

                    b.Property<Guid>("CenterId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("CreatedByUserId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("IdempotencyKey")
                        .HasColumnType("uuid");

                    b.Property<string>("MovementType")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)");

                    b.Property<string>("Notes")
                        .HasColumnType("text");

                    b.Property<DateTime>("OccurredAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("RecipientDoctorProfileId")
                        .HasColumnType("uuid");

                    b.Property<string>("RequestFingerprint")
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.HasKey("Id");

                    b.HasIndex("CenterId");

                    b.HasIndex("MovementType");

                    b.HasIndex("OccurredAt");

                    b.HasIndex("RecipientDoctorProfileId");

                    b.HasIndex("CreatedByUserId", "IdempotencyKey")
                        .IsUnique();

                    b.ToTable("InventoryMovements", null, t =>
                        {
                            t.HasCheckConstraint("CK_InventoryMovements_Adjustment", "(\"MovementType\" = 'ADJUSTMENT' AND \"AdjustmentDirection\" IS NOT NULL AND \"AdjustmentDirection\" IN ('INCREASE','DECREASE') AND \"Notes\" IS NOT NULL AND length(btrim(\"Notes\")) > 0) OR (\"MovementType\" <> 'ADJUSTMENT' AND \"AdjustmentDirection\" IS NULL)");

                            t.HasCheckConstraint("CK_InventoryMovements_Recipient", "\"MovementType\" <> 'WITHDRAWAL' OR \"RecipientDoctorProfileId\" IS NOT NULL");

                            t.HasCheckConstraint("CK_InventoryMovements_Type", "\"MovementType\" IN ('ENTRY','WITHDRAWAL','RETURN','ADJUSTMENT')");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryMovementLine", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("InventoryItemId")
                        .HasColumnType("uuid");

                    b.Property<Guid?>("InventoryLotId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("InventoryMovementId")
                        .HasColumnType("uuid");

                    b.Property<decimal>("Quantity")
                        .HasPrecision(14, 3)
                        .HasColumnType("numeric(14,3)");

                    b.HasKey("Id");

                    b.HasIndex("InventoryItemId");

                    b.HasIndex("InventoryLotId");

                    b.HasIndex("InventoryMovementId", "InventoryItemId");

                    b.ToTable("InventoryMovementLines", null, t =>
                        {
                            t.HasCheckConstraint("CK_InventoryMovementLines_Positive", "\"Quantity\" > 0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryStock", b =>
                {
                    b.Property<Guid>("InventoryItemId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("CenterId")
                        .HasColumnType("uuid");

                    b.Property<decimal>("QuantityOnHand")
                        .ValueGeneratedOnAdd()
                        .HasPrecision(14, 3)
                        .HasColumnType("numeric(14,3)")
                        .HasDefaultValue(0m);

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("InventoryItemId", "CenterId");

                    b.HasIndex("CenterId");

                    b.ToTable("InventoryStocks", null, t =>
                        {
                            t.HasCheckConstraint("CK_InventoryStocks_NonNegative", "\"QuantityOnHand\" >= 0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Patients.PatientProfile", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("BloodType")
                        .IsRequired()
                        .HasMaxLength(10)
                        .HasColumnType("character varying(10)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("EmergencyContactName")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<string>("EmergencyContactPhone")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<string>("Notes")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("IsActive");

                    b.HasIndex("UserId")
                        .IsUnique();

                    b.ToTable("PatientProfiles", null, t =>
                        {
                            t.HasCheckConstraint("CK_PatientProfiles_BloodType", "\"BloodType\" IN ('','A+','A-','B+','B-','AB+','AB-','O+','O-','UNKNOWN')");

                            t.HasCheckConstraint("CK_PatientProfiles_RequiredContact", "length(btrim(\"EmergencyContactPhone\")) >= 0");
                        });
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Appointments.Appointment", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Center", null)
                        .WithMany()
                        .HasForeignKey("CenterId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", null)
                        .WithMany()
                        .HasForeignKey("CreatedByUserId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", null)
                        .WithMany()
                        .HasForeignKey("DoctorId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Patients.PatientProfile", null)
                        .WithMany()
                        .HasForeignKey("PatientId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Specialty", null)
                        .WithMany()
                        .HasForeignKey("SpecialtyId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.Center", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Clinic", "Clinic")
                        .WithMany()
                        .HasForeignKey("ClinicId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Clinic");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicFeaturedDoctor", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Clinic", null)
                        .WithMany()
                        .HasForeignKey("ClinicId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", "Doctor")
                        .WithMany()
                        .HasForeignKey("DoctorProfileId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Doctor");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicMediaAsset", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicMediaItem", "Item")
                        .WithOne("Asset")
                        .HasForeignKey("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicMediaAsset", "MediaItemId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Item");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicMediaExternalSource", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicMediaItem", "Item")
                        .WithOne("External")
                        .HasForeignKey("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicMediaExternalSource", "MediaItemId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Item");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicMediaItem", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Clinic", null)
                        .WithMany()
                        .HasForeignKey("ClinicId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicSiteImage", "LegacyImage")
                        .WithMany()
                        .HasForeignKey("LegacyImageId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.Navigation("LegacyImage");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicService", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Clinic", null)
                        .WithMany()
                        .HasForeignKey("ClinicId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Specialty", null)
                        .WithMany()
                        .HasForeignKey("SpecialtyId")
                        .OnDelete(DeleteBehavior.Restrict);
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicSiteImage", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Clinic", null)
                        .WithMany()
                        .HasForeignKey("ClinicId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicSocialNetwork", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Clinic", "Clinic")
                        .WithMany()
                        .HasForeignKey("ClinicId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Clinic");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorCenter", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Center", "Center")
                        .WithMany()
                        .HasForeignKey("CenterId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", "Doctor")
                        .WithMany("DoctorCenters")
                        .HasForeignKey("DoctorId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Center");

                    b.Navigation("Doctor");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", "User")
                        .WithOne()
                        .HasForeignKey("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", "UserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorSchedule", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Center", "Center")
                        .WithMany()
                        .HasForeignKey("CenterId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", "Doctor")
                        .WithMany()
                        .HasForeignKey("DoctorId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorCenter", "DoctorCenter")
                        .WithMany()
                        .HasForeignKey("DoctorId", "CenterId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Center");

                    b.Navigation("Doctor");

                    b.Navigation("DoctorCenter");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorSpecialty", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", "Doctor")
                        .WithMany("DoctorSpecialties")
                        .HasForeignKey("DoctorId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Specialty", "Specialty")
                        .WithMany("DoctorSpecialties")
                        .HasForeignKey("SpecialtyId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Doctor");

                    b.Navigation("Specialty");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.ClinicalEncounter", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Appointments.Appointment", null)
                        .WithMany()
                        .HasForeignKey("AppointmentId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", null)
                        .WithMany()
                        .HasForeignKey("DoctorProfileId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.PatientMedicalHistoryReview", null)
                        .WithMany()
                        .HasForeignKey("MedicalHistoryReviewId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Patients.PatientProfile", null)
                        .WithMany()
                        .HasForeignKey("PatientProfileId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentEpisode", null)
                        .WithMany()
                        .HasForeignKey("TreatmentEpisodeId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.PatientAllergyEntry", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.PatientMedicalHistoryReview", null)
                        .WithMany()
                        .HasForeignKey("MedicalHistoryReviewId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.PatientConditionEntry", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.PatientMedicalHistoryReview", null)
                        .WithMany()
                        .HasForeignKey("MedicalHistoryReviewId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.PatientMedicalHistoryReview", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Patients.PatientProfile", null)
                        .WithMany()
                        .HasForeignKey("PatientProfileId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", null)
                        .WithMany()
                        .HasForeignKey("ReviewedByUserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.PatientMedicalHistoryReview", null)
                        .WithMany()
                        .HasForeignKey("StateReviewId")
                        .OnDelete(DeleteBehavior.Restrict);
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.PatientMedicationEntry", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.PatientMedicalHistoryReview", null)
                        .WithMany()
                        .HasForeignKey("MedicalHistoryReviewId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.RadiographFile", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.RadiographStudy", "Study")
                        .WithMany("Files")
                        .HasForeignKey("StudyId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Study");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.RadiographStudy", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Clinic", null)
                        .WithMany()
                        .HasForeignKey("ClinicId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.ClinicalEncounter", null)
                        .WithMany()
                        .HasForeignKey("ClinicalEncounterId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.DentalTooth", null)
                        .WithMany()
                        .HasForeignKey("DentalToothId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("ClinicaRamirez.Api.Domain.Patients.PatientProfile", null)
                        .WithMany()
                        .HasForeignKey("PatientProfileId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", null)
                        .WithMany()
                        .HasForeignKey("UploadedByUserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.SoapAddendum", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", null)
                        .WithMany()
                        .HasForeignKey("CreatedByUserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.SoapNote", null)
                        .WithMany()
                        .HasForeignKey("OriginalEntryId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.SoapNote", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.ClinicalEncounter", null)
                        .WithMany()
                        .HasForeignKey("ClinicalEncounterId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", null)
                        .WithMany()
                        .HasForeignKey("SignedByUserId")
                        .OnDelete(DeleteBehavior.Restrict);
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentAnamnesis", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", null)
                        .WithMany()
                        .HasForeignKey("RecordedByUserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentEpisode", null)
                        .WithMany()
                        .HasForeignKey("TreatmentEpisodeId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentEpisode", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Patients.PatientProfile", null)
                        .WithMany()
                        .HasForeignKey("PatientProfileId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", null)
                        .WithMany()
                        .HasForeignKey("PrimaryDoctorProfileId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentFinancialAccount", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentPlan", null)
                        .WithMany()
                        .HasForeignKey("TreatmentPlanId")
                        .OnDelete(DeleteBehavior.Restrict);
                    b.HasOne("ClinicaRamirez.Api.Domain.Patients.PatientProfile", null).WithMany().HasForeignKey("PatientProfileId").OnDelete(DeleteBehavior.Restrict);
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Clinic", null).WithMany().HasForeignKey("ClinicId").OnDelete(DeleteBehavior.Restrict);
                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", null).WithMany().HasForeignKey("RecordedByUserId").OnDelete(DeleteBehavior.Restrict);
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentPayment", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentFinancialAccount", null)
                        .WithMany()
                        .HasForeignKey("FinancialAccountId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", null)
                        .WithMany()
                        .HasForeignKey("RecordedByUserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentPlan", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentEpisode", null)
                        .WithMany()
                        .HasForeignKey("TreatmentEpisodeId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentPlanItem", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentPlan", null)
                        .WithMany()
                        .HasForeignKey("TreatmentPlanId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalAssistants.DentalAssistantProfile", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", "User")
                        .WithOne()
                        .HasForeignKey("ClinicaRamirez.Api.Domain.DentalAssistants.DentalAssistantProfile", "UserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.OdontogramExam", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.ClinicalEncounter", null)
                        .WithMany()
                        .HasForeignKey("ClinicalEncounterId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", null)
                        .WithMany()
                        .HasForeignKey("CreatedByDoctorProfileId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", null)
                        .WithMany()
                        .HasForeignKey("FinalizedByDoctorProfileId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("ClinicaRamirez.Api.Domain.Patients.PatientProfile", null)
                        .WithMany()
                        .HasForeignKey("PatientProfileId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.OdontogramExam", null)
                        .WithMany()
                        .HasForeignKey("PreviousExamId")
                        .OnDelete(DeleteBehavior.Restrict);
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.OdontogramFinding", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.DentalTooth", null)
                        .WithMany()
                        .HasForeignKey("DentalToothId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.OdontogramFindingType", null)
                        .WithMany()
                        .HasForeignKey("FindingTypeId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.OdontogramExam", null)
                        .WithMany()
                        .HasForeignKey("OdontogramExamId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.OdontogramFindingSurface", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.DentalSurface", null)
                        .WithMany()
                        .HasForeignKey("DentalSurfaceId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.OdontogramFinding", null)
                        .WithMany()
                        .HasForeignKey("OdontogramFindingId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalExam", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.ClinicalEncounter", null)
                        .WithMany()
                        .HasForeignKey("ClinicalEncounterId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", null)
                        .WithMany()
                        .HasForeignKey("CreatedByDoctorProfileId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", null)
                        .WithMany()
                        .HasForeignKey("FinalizedByDoctorProfileId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("ClinicaRamirez.Api.Domain.Patients.PatientProfile", null)
                        .WithMany()
                        .HasForeignKey("PatientProfileId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalExam", null)
                        .WithMany()
                        .HasForeignKey("PreviousExamId")
                        .OnDelete(DeleteBehavior.Restrict);
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalFurcationAssessment", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.DentalTooth", null)
                        .WithMany()
                        .HasForeignKey("DentalToothId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalExam", null)
                        .WithMany()
                        .HasForeignKey("PeriodontalExamId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalSiteMeasurement", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.DentalTooth", null)
                        .WithMany()
                        .HasForeignKey("DentalToothId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalExam", null)
                        .WithMany()
                        .HasForeignKey("PeriodontalExamId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalSite", null)
                        .WithMany()
                        .HasForeignKey("PeriodontalSiteId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalToothAssessment", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.DentalTooth", null)
                        .WithMany()
                        .HasForeignKey("DentalToothId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.DentalCharting.PeriodontalExam", null)
                        .WithMany()
                        .HasForeignKey("PeriodontalExamId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.AuditLog", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Restrict);
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.RefreshToken", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.RefreshToken", null)
                        .WithMany()
                        .HasForeignKey("ReplacedByTokenId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", "User")
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.RolePermission", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.Permission", "Permission")
                        .WithMany()
                        .HasForeignKey("PermissionId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.Role", "Role")
                        .WithMany("RolePermissions")
                        .HasForeignKey("RoleId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Permission");

                    b.Navigation("Role");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.UserExternalLogin", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", "User")
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.UserProfilePhoto", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", null)
                        .WithOne()
                        .HasForeignKey("ClinicaRamirez.Api.Domain.Identity.UserProfilePhoto", "UserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.UserRole", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", null)
                        .WithMany()
                        .HasForeignKey("AssignedByUserId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.Role", "Role")
                        .WithMany()
                        .HasForeignKey("RoleId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", "User")
                        .WithMany("UserRoles")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Role");

                    b.Navigation("User");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryItem", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Inventory.InventoryCategory", null)
                        .WithMany()
                        .HasForeignKey("CategoryId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryLot", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Inventory.InventoryItem", null)
                        .WithMany()
                        .HasForeignKey("InventoryItemId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryLotStock", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Center", null)
                        .WithMany()
                        .HasForeignKey("CenterId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Inventory.InventoryLot", null)
                        .WithMany()
                        .HasForeignKey("InventoryLotId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryMovement", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Center", null)
                        .WithMany()
                        .HasForeignKey("CenterId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", null)
                        .WithMany()
                        .HasForeignKey("CreatedByUserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", null)
                        .WithMany()
                        .HasForeignKey("RecipientDoctorProfileId")
                        .OnDelete(DeleteBehavior.Restrict);
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryMovementLine", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Inventory.InventoryItem", null)
                        .WithMany()
                        .HasForeignKey("InventoryItemId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Inventory.InventoryLot", null)
                        .WithMany()
                        .HasForeignKey("InventoryLotId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("ClinicaRamirez.Api.Domain.Inventory.InventoryMovement", null)
                        .WithMany()
                        .HasForeignKey("InventoryMovementId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Inventory.InventoryStock", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.Center", null)
                        .WithMany()
                        .HasForeignKey("CenterId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ClinicaRamirez.Api.Domain.Inventory.InventoryItem", null)
                        .WithMany()
                        .HasForeignKey("InventoryItemId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Patients.PatientProfile", b =>
                {
                    b.HasOne("ClinicaRamirez.Api.Domain.Identity.User", "User")
                        .WithOne()
                        .HasForeignKey("ClinicaRamirez.Api.Domain.Patients.PatientProfile", "UserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.ClinicMediaItem", b =>
                {
                    b.Navigation("Asset");

                    b.Navigation("External");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile", b =>
                {
                    b.Navigation("DoctorCenters");

                    b.Navigation("DoctorSpecialties");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicAdministration.Specialty", b =>
                {
                    b.Navigation("DoctorSpecialties");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.RadiographStudy", b =>
                {
                    b.Navigation("Files");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.Role", b =>
                {
                    b.Navigation("RolePermissions");
                });

            modelBuilder.Entity("ClinicaRamirez.Api.Domain.Identity.User", b =>
                {
                    b.Navigation("UserRoles");
                });
            modelBuilder.Entity("ClinicaRamirez.Api.Domain.ClinicalCare.FinancialCorrection", b =>
            {
                b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
                b.Property<Guid>("FinancialAccountId").HasColumnType("uuid");
                b.Property<Guid?>("TreatmentPaymentId").HasColumnType("uuid");
                b.Property<Guid>("DoctorProfileId").HasColumnType("uuid");
                b.Property<Guid>("IdempotencyKey").HasColumnType("uuid");
                b.Property<decimal>("PreviousAmount").HasPrecision(12,2).HasColumnType("numeric(12,2)");
                b.Property<decimal>("CorrectedAmount").HasPrecision(12,2).HasColumnType("numeric(12,2)");
                b.Property<string>("Reason").IsRequired().HasMaxLength(2000).HasColumnType("character varying(2000)");
                b.Property<DateTime>("CreatedAt").HasColumnType("timestamp with time zone");
                b.HasKey("Id"); b.HasIndex("FinancialAccountId"); b.HasIndex("TreatmentPaymentId"); b.HasIndex("DoctorProfileId","IdempotencyKey").IsUnique();
                b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentFinancialAccount",null).WithMany().HasForeignKey("FinancialAccountId").OnDelete(DeleteBehavior.Restrict).IsRequired().HasConstraintName("FK_FinancialCorrections_Account");
                b.HasOne("ClinicaRamirez.Api.Domain.ClinicalCare.TreatmentPayment",null).WithMany().HasForeignKey("TreatmentPaymentId").OnDelete(DeleteBehavior.Restrict);
                b.HasOne("ClinicaRamirez.Api.Domain.ClinicAdministration.DoctorProfile",null).WithMany().HasForeignKey("DoctorProfileId").OnDelete(DeleteBehavior.Restrict).IsRequired();
                b.ToTable("FinancialCorrections",null,t=>t.HasCheckConstraint("CK_FinancialCorrections_Amounts", "\"PreviousAmount\" >= 0 AND \"CorrectedAmount\" >= 0 AND length(btrim(\"Reason\")) > 0"));
            });
#pragma warning restore 612, 618
        }
    }
}
