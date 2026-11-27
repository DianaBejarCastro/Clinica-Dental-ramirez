using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicaRamirez.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPrivateRadiographs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RadiographStudies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClinicId = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    UploadedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClinicalEncounterId = table.Column<Guid>(type: "uuid", nullable: true),
                    DentalToothId = table.Column<int>(type: "integer", nullable: true),
                    StudyType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AcquiredOn = table.Column<DateOnly>(type: "date", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Region = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Findings = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Status = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RadiographStudies", x => x.Id);
                    table.CheckConstraint("CK_RadiographStudies_Status", "\"Status\" IN ('PENDING','READY','CLEANED')");
                    table.CheckConstraint("CK_RadiographStudies_Type", "\"StudyType\" IN ('PERIAPICAL','BITEWING','OCCLUSAL','PANORAMIC','CEPHALOMETRIC','CBCT','OTHER')");
                    table.ForeignKey(
                        name: "FK_RadiographStudies_ClinicalEncounters_ClinicalEncounterId",
                        column: x => x.ClinicalEncounterId,
                        principalTable: "ClinicalEncounters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RadiographStudies_Clinics_ClinicId",
                        column: x => x.ClinicId,
                        principalTable: "Clinics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RadiographStudies_DentalTeeth_DentalToothId",
                        column: x => x.DentalToothId,
                        principalTable: "DentalTeeth",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RadiographStudies_PatientProfiles_PatientProfileId",
                        column: x => x.PatientProfileId,
                        principalTable: "PatientProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RadiographStudies_Users_UploadedByUserId",
                        column: x => x.UploadedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RadiographFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StudyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    MimeType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Width = table.Column<int>(type: "integer", nullable: false),
                    Height = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RadiographFiles", x => x.Id);
                    table.CheckConstraint("CK_RadiographFiles_Size", "\"SizeBytes\" > 0 AND \"SizeBytes\" <= 20971520 AND \"Width\" > 0 AND \"Height\" > 0");
                    table.ForeignKey(
                        name: "FK_RadiographFiles_RadiographStudies_StudyId",
                        column: x => x.StudyId,
                        principalTable: "RadiographStudies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RadiographFiles_ObjectKey",
                table: "RadiographFiles",
                column: "ObjectKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RadiographFiles_StudyId",
                table: "RadiographFiles",
                column: "StudyId");

            migrationBuilder.CreateIndex(
                name: "IX_RadiographStudies_ClinicalEncounterId",
                table: "RadiographStudies",
                column: "ClinicalEncounterId");

            migrationBuilder.CreateIndex(
                name: "IX_RadiographStudies_ClinicId",
                table: "RadiographStudies",
                column: "ClinicId");

            migrationBuilder.CreateIndex(
                name: "IX_RadiographStudies_DentalToothId",
                table: "RadiographStudies",
                column: "DentalToothId");

            migrationBuilder.CreateIndex(
                name: "IX_RadiographStudies_PatientProfileId_Status_AcquiredOn",
                table: "RadiographStudies",
                columns: new[] { "PatientProfileId", "Status", "AcquiredOn" });

            migrationBuilder.CreateIndex(
                name: "IX_RadiographStudies_Status_UploadedAt",
                table: "RadiographStudies",
                columns: new[] { "Status", "UploadedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_RadiographStudies_UploadedByUserId",
                table: "RadiographStudies",
                column: "UploadedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RadiographFiles");

            migrationBuilder.DropTable(
                name: "RadiographStudies");
        }
    }
}
