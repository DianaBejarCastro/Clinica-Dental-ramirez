using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicaRamirez.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPatientTreatmentBilling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PatientTreatmentBillingVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TreatmentPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    PreviousVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlanDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Diagnosis = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Extractions = table.Column<bool>(type: "boolean", nullable: true),
                    Description = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    SignatureName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    SignatureImage = table.Column<byte[]>(type: "bytea", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientTreatmentBillingVersions", x => x.Id);
                    table.UniqueConstraint("AK_PatientTreatmentBillingVersions_TreatmentPlanId_Id", x => new { x.TreatmentPlanId, x.Id });
                    table.CheckConstraint("CK_PatientTreatmentBillingVersions_Revision", "\"Revision\" > 0");
                    table.CheckConstraint("CK_PatientTreatmentBillingVersions_Signature", "\"SignatureImage\" IS NULL OR (octet_length(\"SignatureImage\") <= 131072 AND \"SignatureName\" IS NOT NULL AND length(btrim(\"SignatureName\")) > 0)");
                    table.ForeignKey(
                        name: "FK_PatientTreatmentBillingVersions_PatientTreatmentBillingVers~",
                        columns: x => new { x.TreatmentPlanId, x.PreviousVersionId },
                        principalTable: "PatientTreatmentBillingVersions",
                        principalColumns: new[] { "TreatmentPlanId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PatientTreatmentBillingVersions_TreatmentPlans_TreatmentPla~",
                        column: x => x.TreatmentPlanId,
                        principalTable: "TreatmentPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PatientTreatmentBillingVersions_Users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TreatmentPaymentSignatures",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TreatmentPaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    SignatureName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    SignatureImage = table.Column<byte[]>(type: "bytea", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TreatmentPaymentSignatures", x => x.Id);
                    table.CheckConstraint("CK_TreatmentPaymentSignatures_Image", "\"SignatureImage\" IS NULL OR (octet_length(\"SignatureImage\") <= 131072 AND \"SignatureName\" IS NOT NULL AND length(btrim(\"SignatureName\")) > 0)");
                    table.ForeignKey(
                        name: "FK_TreatmentPaymentSignatures_TreatmentPayments_TreatmentPayme~",
                        column: x => x.TreatmentPaymentId,
                        principalTable: "TreatmentPayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PatientTreatmentInstallments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientTreatmentBillingVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientTreatmentInstallments", x => x.Id);
                    table.CheckConstraint("CK_PatientTreatmentInstallments_Amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_PatientTreatmentInstallments_Number", "\"Number\" BETWEEN 1 AND 240");
                    table.ForeignKey(
                        name: "FK_PatientTreatmentInstallments_PatientTreatmentBillingVersion~",
                        column: x => x.PatientTreatmentBillingVersionId,
                        principalTable: "PatientTreatmentBillingVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PatientTreatmentBillingVersions_TreatmentPlanId_PreviousVer~",
                table: "PatientTreatmentBillingVersions",
                columns: new[] { "TreatmentPlanId", "PreviousVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_PatientTreatmentBillingVersions_TreatmentPlanId_Revision",
                table: "PatientTreatmentBillingVersions",
                columns: new[] { "TreatmentPlanId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PatientTreatmentBillingVersions_UpdatedByUserId",
                table: "PatientTreatmentBillingVersions",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PatientTreatmentInstallments_PatientTreatmentBillingVersion~",
                table: "PatientTreatmentInstallments",
                columns: new[] { "PatientTreatmentBillingVersionId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TreatmentPaymentSignatures_TreatmentPaymentId",
                table: "TreatmentPaymentSignatures",
                column: "TreatmentPaymentId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PatientTreatmentInstallments");

            migrationBuilder.DropTable(
                name: "TreatmentPaymentSignatures");

            migrationBuilder.DropTable(
                name: "PatientTreatmentBillingVersions");
        }
    }
}
