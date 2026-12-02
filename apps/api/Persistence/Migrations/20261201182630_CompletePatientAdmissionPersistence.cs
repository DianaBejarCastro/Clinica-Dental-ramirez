using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicaRamirez.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CompletePatientAdmissionPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "AdmissionDate",
                table: "PatientAdmissions",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AssignedDentistId",
                table: "PatientAdmissions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactEmail",
                table: "PatientAdmissions",
                type: "character varying(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "HistoricalFirstConsultationDate",
                table: "PatientAdmissions",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Landline",
                table: "PatientAdmissions",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecordIdentifier",
                table: "PatientAdmissions",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferralKind",
                table: "PatientAdmissions",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReferredByDoctorId",
                table: "PatientAdmissions",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "PatientAdmissions" AS admission
                SET "ContactEmail" = person."Email"
                FROM "PatientProfiles" AS patient
                JOIN "Users" AS person ON person."Id" = patient."UserId"
                WHERE admission."PatientProfileId" = patient."Id";
                UPDATE "PatientAdmissions" SET "ReferralKind" = 'SELF'
                WHERE "ReferredBy" = 'Por cuenta propia';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_PatientAdmissions_AssignedDentistId",
                table: "PatientAdmissions",
                column: "AssignedDentistId");

            migrationBuilder.CreateIndex(
                name: "IX_PatientAdmissions_RecordIdentifier",
                table: "PatientAdmissions",
                column: "RecordIdentifier",
                unique: true,
                filter: "\"RecordIdentifier\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PatientAdmissions_ReferredByDoctorId",
                table: "PatientAdmissions",
                column: "ReferredByDoctorId");

            migrationBuilder.AddForeignKey(
                name: "FK_PatientAdmissions_DoctorProfiles_AssignedDentistId",
                table: "PatientAdmissions",
                column: "AssignedDentistId",
                principalTable: "DoctorProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PatientAdmissions_DoctorProfiles_ReferredByDoctorId",
                table: "PatientAdmissions",
                column: "ReferredByDoctorId",
                principalTable: "DoctorProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PatientAdmissions_DoctorProfiles_AssignedDentistId",
                table: "PatientAdmissions");

            migrationBuilder.DropForeignKey(
                name: "FK_PatientAdmissions_DoctorProfiles_ReferredByDoctorId",
                table: "PatientAdmissions");

            migrationBuilder.DropIndex(
                name: "IX_PatientAdmissions_AssignedDentistId",
                table: "PatientAdmissions");

            migrationBuilder.DropIndex(
                name: "IX_PatientAdmissions_RecordIdentifier",
                table: "PatientAdmissions");

            migrationBuilder.DropIndex(
                name: "IX_PatientAdmissions_ReferredByDoctorId",
                table: "PatientAdmissions");

            migrationBuilder.DropColumn(
                name: "AdmissionDate",
                table: "PatientAdmissions");

            migrationBuilder.DropColumn(
                name: "AssignedDentistId",
                table: "PatientAdmissions");

            migrationBuilder.DropColumn(
                name: "ContactEmail",
                table: "PatientAdmissions");

            migrationBuilder.DropColumn(
                name: "HistoricalFirstConsultationDate",
                table: "PatientAdmissions");

            migrationBuilder.DropColumn(
                name: "Landline",
                table: "PatientAdmissions");

            migrationBuilder.DropColumn(
                name: "RecordIdentifier",
                table: "PatientAdmissions");

            migrationBuilder.DropColumn(
                name: "ReferralKind",
                table: "PatientAdmissions");

            migrationBuilder.DropColumn(
                name: "ReferredByDoctorId",
                table: "PatientAdmissions");
        }
    }
}
