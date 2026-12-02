using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicaRamirez.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GenerateUniquePatientRecordNumbers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PatientAdmissions_RecordIdentifier",
                table: "PatientAdmissions");

            migrationBuilder.CreateSequence(
                name: "PatientRecordNumberSequence");

            migrationBuilder.Sql("""
                SELECT setval('"PatientRecordNumberSequence"', GREATEST(1,
                    COALESCE((SELECT MAX(substring("RecordIdentifier" FROM 4)::bigint)
                        FROM "PatientAdmissions" WHERE "RecordIdentifier" ~ '^HC-[0-9]{1,18}$'), 0) + 1), false);
                UPDATE "PatientAdmissions"
                SET "RecordIdentifier" = 'HC-' || nextval('"PatientRecordNumberSequence"')::text
                WHERE "RecordIdentifier" IS NULL OR length(btrim("RecordIdentifier")) = 0;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "RecordIdentifier",
                table: "PatientAdmissions",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValueSql: "'HC-' || nextval('\"PatientRecordNumberSequence\"')::text",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PatientAdmissions_RecordIdentifier",
                table: "PatientAdmissions",
                column: "RecordIdentifier",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PatientAdmissions_RecordIdentifier",
                table: "PatientAdmissions",
                sql: "length(btrim(\"RecordIdentifier\")) > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PatientAdmissions_RecordIdentifier",
                table: "PatientAdmissions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PatientAdmissions_RecordIdentifier",
                table: "PatientAdmissions");

            migrationBuilder.AlterColumn<string>(
                name: "RecordIdentifier",
                table: "PatientAdmissions",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldDefaultValueSql: "'HC-' || nextval('\"PatientRecordNumberSequence\"')::text");

            migrationBuilder.DropSequence(
                name: "PatientRecordNumberSequence");

            migrationBuilder.CreateIndex(
                name: "IX_PatientAdmissions_RecordIdentifier",
                table: "PatientAdmissions",
                column: "RecordIdentifier",
                unique: true,
                filter: "\"RecordIdentifier\" IS NOT NULL");
        }
    }
}
