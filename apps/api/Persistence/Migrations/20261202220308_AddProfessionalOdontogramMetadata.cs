using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicaRamirez.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProfessionalOdontogramMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClinicalStatus",
                table: "OdontogramToothChangeFindings",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Material",
                table: "OdontogramToothChangeFindings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TreatmentStage",
                table: "OdontogramToothChangeFindings",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClinicalStatus",
                table: "OdontogramFindings",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Material",
                table: "OdontogramFindings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TreatmentStage",
                table: "OdontogramFindings",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClinicalStatus",
                table: "OdontogramToothChangeFindings");

            migrationBuilder.DropColumn(
                name: "Material",
                table: "OdontogramToothChangeFindings");

            migrationBuilder.DropColumn(
                name: "TreatmentStage",
                table: "OdontogramToothChangeFindings");

            migrationBuilder.DropColumn(
                name: "ClinicalStatus",
                table: "OdontogramFindings");

            migrationBuilder.DropColumn(
                name: "Material",
                table: "OdontogramFindings");

            migrationBuilder.DropColumn(
                name: "TreatmentStage",
                table: "OdontogramFindings");
        }
    }
}
