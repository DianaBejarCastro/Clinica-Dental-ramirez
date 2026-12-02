using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicaRamirez.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPatientConsultationSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "TreatmentEpisodes",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClinicalEncounterId",
                table: "PatientTreatmentBillingVersions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClinicalEncounterId",
                table: "OrthodonticVersions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClinicalEncounterId",
                table: "OrthodonticDentalVersions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClinicalEncounterId",
                table: "ImplantSurgeryVersions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "MedicalHistoryReviewId",
                table: "ClinicalEncounters",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "AppointmentId",
                table: "ClinicalEncounters",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "PatientConsultationId",
                table: "ClinicalEncounters",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PatientConsultationProfileChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClinicalEncounterId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SnapshotJson = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientConsultationProfileChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PatientConsultationProfileChanges_ClinicalEncounters_Clinic~",
                        column: x => x.ClinicalEncounterId,
                        principalTable: "ClinicalEncounters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PatientConsultationProfileChanges_Users_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PatientConsultations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    DoctorProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    CenterId = table.Column<Guid>(type: "uuid", nullable: false),
                    SpecialtyId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConsultationType = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    Reason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    ClinicalAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    ActiveEncounterId = table.Column<Guid>(type: "uuid", nullable: true),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientConsultations", x => x.Id);
                    table.CheckConstraint("CK_PatientConsultations_State", "length(btrim(\"Reason\")) > 0 AND \"Revision\" >= 0 AND ((\"Status\" = 'OPEN' AND \"EndedAt\" IS NULL) OR (\"Status\" = 'COMPLETED' AND \"EndedAt\" >= \"StartedAt\"))");
                    table.CheckConstraint("CK_PatientConsultations_Type", "\"ConsultationType\" IN ('INITIAL','CONTROL','URGENCY','PROCEDURE')");
                    table.ForeignKey(
                        name: "FK_PatientConsultations_Centers_CenterId",
                        column: x => x.CenterId,
                        principalTable: "Centers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PatientConsultations_ClinicalEncounters_ActiveEncounterId",
                        column: x => x.ActiveEncounterId,
                        principalTable: "ClinicalEncounters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PatientConsultations_DoctorProfiles_DoctorProfileId",
                        column: x => x.DoctorProfileId,
                        principalTable: "DoctorProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PatientConsultations_PatientProfiles_PatientProfileId",
                        column: x => x.PatientProfileId,
                        principalTable: "PatientProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PatientConsultations_Specialties_SpecialtyId",
                        column: x => x.SpecialtyId,
                        principalTable: "Specialties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PatientTreatmentBillingVersions_ClinicalEncounterId",
                table: "PatientTreatmentBillingVersions",
                column: "ClinicalEncounterId");

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticVersions_ClinicalEncounterId",
                table: "OrthodonticVersions",
                column: "ClinicalEncounterId");

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticDentalVersions_ClinicalEncounterId",
                table: "OrthodonticDentalVersions",
                column: "ClinicalEncounterId");

            migrationBuilder.CreateIndex(
                name: "IX_ImplantSurgeryVersions_ClinicalEncounterId",
                table: "ImplantSurgeryVersions",
                column: "ClinicalEncounterId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalEncounters_PatientConsultationId_TreatmentEpisodeId",
                table: "ClinicalEncounters",
                columns: new[] { "PatientConsultationId", "TreatmentEpisodeId" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicalEncounters_Source",
                table: "ClinicalEncounters",
                sql: "(\"AppointmentId\" IS NOT NULL AND \"PatientConsultationId\" IS NULL) OR (\"AppointmentId\" IS NULL AND \"PatientConsultationId\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_PatientConsultationProfileChanges_ClinicalEncounterId_Recor~",
                table: "PatientConsultationProfileChanges",
                columns: new[] { "ClinicalEncounterId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PatientConsultationProfileChanges_RecordedByUserId",
                table: "PatientConsultationProfileChanges",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PatientConsultations_ActiveEncounterId",
                table: "PatientConsultations",
                column: "ActiveEncounterId");

            migrationBuilder.CreateIndex(
                name: "IX_PatientConsultations_CenterId",
                table: "PatientConsultations",
                column: "CenterId");

            migrationBuilder.CreateIndex(
                name: "IX_PatientConsultations_DoctorProfileId_IdempotencyKey",
                table: "PatientConsultations",
                columns: new[] { "DoctorProfileId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PatientConsultations_DoctorProfileId_PatientProfileId",
                table: "PatientConsultations",
                columns: new[] { "DoctorProfileId", "PatientProfileId" },
                unique: true,
                filter: "\"Status\" = 'OPEN'");

            migrationBuilder.CreateIndex(
                name: "IX_PatientConsultations_PatientProfileId_ClinicalAt",
                table: "PatientConsultations",
                columns: new[] { "PatientProfileId", "ClinicalAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PatientConsultations_SpecialtyId",
                table: "PatientConsultations",
                column: "SpecialtyId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClinicalEncounters_PatientConsultations_PatientConsultation~",
                table: "ClinicalEncounters",
                column: "PatientConsultationId",
                principalTable: "PatientConsultations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ImplantSurgeryVersions_ClinicalEncounters_ClinicalEncounter~",
                table: "ImplantSurgeryVersions",
                column: "ClinicalEncounterId",
                principalTable: "ClinicalEncounters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrthodonticDentalVersions_ClinicalEncounters_ClinicalEncoun~",
                table: "OrthodonticDentalVersions",
                column: "ClinicalEncounterId",
                principalTable: "ClinicalEncounters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrthodonticVersions_ClinicalEncounters_ClinicalEncounterId",
                table: "OrthodonticVersions",
                column: "ClinicalEncounterId",
                principalTable: "ClinicalEncounters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PatientTreatmentBillingVersions_ClinicalEncounters_Clinical~",
                table: "PatientTreatmentBillingVersions",
                column: "ClinicalEncounterId",
                principalTable: "ClinicalEncounters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // The active child must belong to this parent. A nullable legacy parent cannot
            // be an EF alternate key; PostgreSQL enforces this additional relational invariant.
            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX "UX_ClinicalEncounters_Id_Consultation"
                    ON "ClinicalEncounters" ("Id", "PatientConsultationId");
                ALTER TABLE "PatientConsultations"
                    ADD CONSTRAINT "FK_PatientConsultations_ActiveEncounter_SameConsultation"
                    FOREIGN KEY ("ActiveEncounterId", "Id")
                    REFERENCES "ClinicalEncounters" ("Id", "PatientConsultationId")
                    MATCH SIMPLE ON DELETE RESTRICT;
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "PatientConsultations"
                    DROP CONSTRAINT "FK_PatientConsultations_ActiveEncounter_SameConsultation";
                DROP INDEX "UX_ClinicalEncounters_Id_Consultation";
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_ClinicalEncounters_PatientConsultations_PatientConsultation~",
                table: "ClinicalEncounters");

            migrationBuilder.DropForeignKey(
                name: "FK_ImplantSurgeryVersions_ClinicalEncounters_ClinicalEncounter~",
                table: "ImplantSurgeryVersions");

            migrationBuilder.DropForeignKey(
                name: "FK_OrthodonticDentalVersions_ClinicalEncounters_ClinicalEncoun~",
                table: "OrthodonticDentalVersions");

            migrationBuilder.DropForeignKey(
                name: "FK_OrthodonticVersions_ClinicalEncounters_ClinicalEncounterId",
                table: "OrthodonticVersions");

            migrationBuilder.DropForeignKey(
                name: "FK_PatientTreatmentBillingVersions_ClinicalEncounters_Clinical~",
                table: "PatientTreatmentBillingVersions");

            migrationBuilder.DropTable(
                name: "PatientConsultationProfileChanges");

            migrationBuilder.DropTable(
                name: "PatientConsultations");

            migrationBuilder.DropIndex(
                name: "IX_PatientTreatmentBillingVersions_ClinicalEncounterId",
                table: "PatientTreatmentBillingVersions");

            migrationBuilder.DropIndex(
                name: "IX_OrthodonticVersions_ClinicalEncounterId",
                table: "OrthodonticVersions");

            migrationBuilder.DropIndex(
                name: "IX_OrthodonticDentalVersions_ClinicalEncounterId",
                table: "OrthodonticDentalVersions");

            migrationBuilder.DropIndex(
                name: "IX_ImplantSurgeryVersions_ClinicalEncounterId",
                table: "ImplantSurgeryVersions");

            migrationBuilder.DropIndex(
                name: "IX_ClinicalEncounters_PatientConsultationId_TreatmentEpisodeId",
                table: "ClinicalEncounters");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicalEncounters_Source",
                table: "ClinicalEncounters");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "TreatmentEpisodes");

            migrationBuilder.DropColumn(
                name: "ClinicalEncounterId",
                table: "PatientTreatmentBillingVersions");

            migrationBuilder.DropColumn(
                name: "ClinicalEncounterId",
                table: "OrthodonticVersions");

            migrationBuilder.DropColumn(
                name: "ClinicalEncounterId",
                table: "OrthodonticDentalVersions");

            migrationBuilder.DropColumn(
                name: "ClinicalEncounterId",
                table: "ImplantSurgeryVersions");

            migrationBuilder.DropColumn(
                name: "PatientConsultationId",
                table: "ClinicalEncounters");

            migrationBuilder.AlterColumn<Guid>(
                name: "MedicalHistoryReviewId",
                table: "ClinicalEncounters",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AppointmentId",
                table: "ClinicalEncounters",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
