using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ClinicaRamirez.Api.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261127010000_AddStandaloneChargesAndCorrections")]
public sealed partial class AddStandaloneChargesAndCorrections : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
ALTER TABLE "TreatmentFinancialAccounts" ALTER COLUMN "TreatmentPlanId" DROP NOT NULL;
ALTER TABLE "TreatmentFinancialAccounts"
 ADD COLUMN "PatientProfileId" uuid NULL CONSTRAINT "FK_TreatmentFinancialAccounts_PatientProfiles_PatientProfileId" REFERENCES "PatientProfiles"("Id") ON DELETE RESTRICT,
 ADD COLUMN "ClinicId" uuid NULL CONSTRAINT "FK_TreatmentFinancialAccounts_Clinics_ClinicId" REFERENCES "Clinics"("Id") ON DELETE RESTRICT,
 ADD COLUMN "RecordedByUserId" uuid NULL CONSTRAINT "FK_TreatmentFinancialAccounts_Users_RecordedByUserId" REFERENCES "Users"("Id") ON DELETE RESTRICT,
 ADD COLUMN "IdempotencyKey" uuid NULL,
 ADD COLUMN "Concept" varchar(200) NULL,
 ADD CONSTRAINT "CK_FinancialAccount_Source" CHECK ("TreatmentPlanId" IS NOT NULL OR ("PatientProfileId" IS NOT NULL AND "ClinicId" IS NOT NULL AND "RecordedByUserId" IS NOT NULL AND "IdempotencyKey" IS NOT NULL AND "Concept" IS NOT NULL AND length(btrim("Concept")) > 0));
CREATE INDEX "IX_TreatmentFinancialAccounts_PatientProfileId" ON "TreatmentFinancialAccounts"("PatientProfileId");
CREATE INDEX "IX_TreatmentFinancialAccounts_ClinicId" ON "TreatmentFinancialAccounts"("ClinicId");
CREATE UNIQUE INDEX "IX_TreatmentFinancialAccounts_RecordedByUserId_IdempotencyKey" ON "TreatmentFinancialAccounts"("RecordedByUserId","IdempotencyKey");
INSERT INTO "RolePermissions" ("RoleId","PermissionId","AssignedAt")
SELECT r."Id",p."Id",CURRENT_TIMESTAMP FROM "Roles" r CROSS JOIN "Permissions" p
WHERE r."Code"='DOCTOR' AND p."Code" IN ('payments.view','payments.create')
ON CONFLICT DO NOTHING;
CREATE TABLE "FinancialCorrections" (
 "Id" uuid CONSTRAINT "PK_FinancialCorrections" PRIMARY KEY,
 "FinancialAccountId" uuid NOT NULL CONSTRAINT "FK_FinancialCorrections_Account" REFERENCES "TreatmentFinancialAccounts"("Id") ON DELETE RESTRICT,
 "TreatmentPaymentId" uuid NULL CONSTRAINT "FK_FinancialCorrections_TreatmentPayments_TreatmentPaymentId" REFERENCES "TreatmentPayments"("Id") ON DELETE RESTRICT,
 "DoctorProfileId" uuid NOT NULL CONSTRAINT "FK_FinancialCorrections_DoctorProfiles_DoctorProfileId" REFERENCES "DoctorProfiles"("Id") ON DELETE RESTRICT,
 "IdempotencyKey" uuid NOT NULL,
 "PreviousAmount" numeric(12,2) NOT NULL,
 "CorrectedAmount" numeric(12,2) NOT NULL,
 "Reason" varchar(2000) NOT NULL,
 "CreatedAt" timestamptz NOT NULL,
 CONSTRAINT "CK_FinancialCorrections_Amounts" CHECK ("PreviousAmount" >= 0 AND "CorrectedAmount" >= 0 AND length(btrim("Reason")) > 0)
);
CREATE UNIQUE INDEX "IX_FinancialCorrections_DoctorProfileId_IdempotencyKey" ON "FinancialCorrections"("DoctorProfileId","IdempotencyKey");
CREATE INDEX "IX_FinancialCorrections_FinancialAccountId" ON "FinancialCorrections"("FinancialAccountId");
CREATE INDEX "IX_FinancialCorrections_TreatmentPaymentId" ON "FinancialCorrections"("TreatmentPaymentId");
""");
    }
    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new NotSupportedException("Los registros financieros deben conservarse. Reversión manual revisada requerida.");
}
