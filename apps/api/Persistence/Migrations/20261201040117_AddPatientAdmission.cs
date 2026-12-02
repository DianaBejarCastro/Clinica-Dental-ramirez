using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicaRamirez.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPatientAdmission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PatientAdmissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    CityOrOrigin = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    OfficeAddress = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    OfficePhone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    MaritalStatus = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Occupation = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    BirthPlace = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    FamilyHistory = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    PregnancyStatus = table.Column<bool>(type: "boolean", nullable: true),
                    PreviousSurgery = table.Column<bool>(type: "boolean", nullable: true),
                    CurrentMedicalTreatment = table.Column<bool>(type: "boolean", nullable: true),
                    CurrentMedication = table.Column<bool>(type: "boolean", nullable: true),
                    UnusualAnesthesiaReaction = table.Column<bool>(type: "boolean", nullable: true),
                    PostInjuryBleeding = table.Column<bool>(type: "boolean", nullable: true),
                    DrugAllergy = table.Column<bool>(type: "boolean", nullable: true),
                    FrequentFainting = table.Column<bool>(type: "boolean", nullable: true),
                    SurgicalRisk = table.Column<bool>(type: "boolean", nullable: true),
                    MedicalAlerts = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    ReferredBy = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ConsultationReason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    Status = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Draft = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientAdmissions", x => x.Id);
                    table.CheckConstraint("CK_PatientAdmissions_Completed", "(\"Status\" = 'COMPLETE' AND \"CompletedAt\" IS NOT NULL) OR (\"Status\" = 'DRAFT' AND \"CompletedAt\" IS NULL)");
                    table.CheckConstraint("CK_PatientAdmissions_Status", "\"Status\" IN ('DRAFT','COMPLETE') AND \"Draft\" = (\"Status\" = 'DRAFT')");
                    table.ForeignKey(
                        name: "FK_PatientAdmissions_PatientProfiles_PatientProfileId",
                        column: x => x.PatientProfileId,
                        principalTable: "PatientProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PatientAdmissions_Users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PatientAdmissions_PatientProfileId",
                table: "PatientAdmissions",
                column: "PatientProfileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PatientAdmissions_UpdatedByUserId",
                table: "PatientAdmissions",
                column: "UpdatedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PatientAdmissions");
        }
    }
}
