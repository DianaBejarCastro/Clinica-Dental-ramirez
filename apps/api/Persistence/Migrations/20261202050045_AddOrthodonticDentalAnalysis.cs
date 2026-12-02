using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ClinicaRamirez.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrthodonticDentalAnalysis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrthodonticDentalVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrthodonticPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    PreviousVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    BoltonAnteriorDiagnosis = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    BoltonTotalDiagnosis = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    UpperArchShape = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    LowerArchShape = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ArchHeight = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ArchWidth = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    OverbiteMm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    OverjetMm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    DentalAlignment = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    AngleClass = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    AngleDivision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    SpeeCurve = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    PosteriorCrossbite = table.Column<bool>(type: "boolean", nullable: true),
                    CrossbiteType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    CrossbiteLeft = table.Column<bool>(type: "boolean", nullable: true),
                    CrossbiteRight = table.Column<bool>(type: "boolean", nullable: true),
                    IntermolarDistanceMm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    IntercanineDistanceMm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    RadiographicFindings = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrthodonticDentalVersions", x => x.Id);
                    table.UniqueConstraint("AK_OrthodonticDentalVersions_OrthodonticPlanId_Id", x => new { x.OrthodonticPlanId, x.Id });
                    table.CheckConstraint("CK_OrthodonticDentalVersions_AngleClass", "\"AngleClass\" IS NULL OR \"AngleClass\" IN ('CLASS_I','CLASS_II','CLASS_III')");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_AngleDivision", "\"AngleDivision\" IS NULL OR \"AngleDivision\" IN ('DIV_1','DIV_2')");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_ArchHeight", "\"ArchHeight\" IS NULL OR \"ArchHeight\" IN ('CONTRACTED','NORMAL')");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_ArchWidth", "\"ArchWidth\" IS NULL OR \"ArchWidth\" IN ('ANCHOR_FLAT','NORMAL')");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_BoltonAnteriorDiagnosis", "\"BoltonAnteriorDiagnosis\" IS NULL OR \"BoltonAnteriorDiagnosis\" IN ('NORMAL','UPPER_EXCESS','LOWER_EXCESS')");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_BoltonTotalDiagnosis", "\"BoltonTotalDiagnosis\" IS NULL OR \"BoltonTotalDiagnosis\" IN ('NORMAL','UPPER_EXCESS','LOWER_EXCESS')");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_Crossbite", "\"PosteriorCrossbite\" IS TRUE OR (\"CrossbiteType\" IS NULL AND \"CrossbiteLeft\" IS NULL AND \"CrossbiteRight\" IS NULL)");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_CrossbiteType", "\"CrossbiteType\" IS NULL OR \"CrossbiteType\" IN ('UNILATERAL','BILATERAL')");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_DentalAlignment", "\"DentalAlignment\" IS NULL OR \"DentalAlignment\" IN ('ADEQUATE','MILD_CROWDING','MODERATE_CROWDING','SEVERE_CROWDING')");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_Division", "\"AngleDivision\" IS NULL OR (\"AngleClass\" IS NOT NULL AND \"AngleClass\" = 'CLASS_II')");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_LowerArchShape", "\"LowerArchShape\" IS NULL OR \"LowerArchShape\" IN ('OVOID','SQUARE','TRIANGULAR')");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_Measures", "(\"OverbiteMm\" IS NULL OR \"OverbiteMm\" BETWEEN -30 AND 30) AND (\"OverjetMm\" IS NULL OR \"OverjetMm\" BETWEEN -30 AND 30) AND (\"IntermolarDistanceMm\" IS NULL OR \"IntermolarDistanceMm\" BETWEEN 0 AND 150) AND (\"IntercanineDistanceMm\" IS NULL OR \"IntercanineDistanceMm\" BETWEEN 0 AND 150)");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_Revision", "\"Revision\" > 0");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_SpeeCurve", "\"SpeeCurve\" IS NULL OR \"SpeeCurve\" IN ('FLAT','MODERATE','ACCENTUATED')");
                    table.CheckConstraint("CK_OrthodonticDentalVersions_UpperArchShape", "\"UpperArchShape\" IS NULL OR \"UpperArchShape\" IN ('OVOID','SQUARE','TRIANGULAR')");
                    table.ForeignKey(
                        name: "FK_OrthodonticDentalVersions_OrthodonticDentalVersions_Orthodo~",
                        columns: x => new { x.OrthodonticPlanId, x.PreviousVersionId },
                        principalTable: "OrthodonticDentalVersions",
                        principalColumns: new[] { "OrthodonticPlanId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrthodonticDentalVersions_OrthodonticPlans_OrthodonticPlanId",
                        column: x => x.OrthodonticPlanId,
                        principalTable: "OrthodonticPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrthodonticDentalVersions_Users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrthodonticReferralSpecialties",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrthodonticReferralSpecialties", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "OrthodonticDentalArches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrthodonticDentalVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Arch = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    AvailableSpaceMm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    Diagnosis = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrthodonticDentalArches", x => x.Id);
                    table.CheckConstraint("CK_OrthodonticDentalArches_Arch", "\"Arch\" IN ('UPPER','LOWER')");
                    table.CheckConstraint("CK_OrthodonticDentalArches_Diagnosis", "\"Diagnosis\" IS NULL OR \"Diagnosis\" IN ('NONE','MILD_CROWDING','MODERATE_CROWDING','SEVERE_CROWDING','SPACING')");
                    table.CheckConstraint("CK_OrthodonticDentalArches_Space", "\"AvailableSpaceMm\" IS NULL OR \"AvailableSpaceMm\" BETWEEN 0 AND 200");
                    table.ForeignKey(
                        name: "FK_OrthodonticDentalArches_OrthodonticDentalVersions_Orthodont~",
                        column: x => x.OrthodonticDentalVersionId,
                        principalTable: "OrthodonticDentalVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrthodonticDentalRadiographs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrthodonticDentalVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RadiographId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrthodonticDentalRadiographs", x => x.Id);
                    table.CheckConstraint("CK_OrthodonticDentalRadiographs_Kind", "\"Kind\" IN ('PANORAMIC','PERIAPICAL')");
                    table.ForeignKey(
                        name: "FK_OrthodonticDentalRadiographs_OrthodonticDentalVersions_Orth~",
                        column: x => x.OrthodonticDentalVersionId,
                        principalTable: "OrthodonticDentalVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrthodonticDentalRadiographs_RadiographStudies_RadiographId",
                        column: x => x.RadiographId,
                        principalTable: "RadiographStudies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrthodonticDentalWidths",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrthodonticDentalVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    DentalToothId = table.Column<int>(type: "integer", nullable: false),
                    WidthMm = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrthodonticDentalWidths", x => x.Id);
                    table.CheckConstraint("CK_OrthodonticDentalWidths_Width", "\"WidthMm\" > 0 AND \"WidthMm\" <= 30");
                    table.ForeignKey(
                        name: "FK_OrthodonticDentalWidths_DentalTeeth_DentalToothId",
                        column: x => x.DentalToothId,
                        principalTable: "DentalTeeth",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrthodonticDentalWidths_OrthodonticDentalVersions_Orthodont~",
                        column: x => x.OrthodonticDentalVersionId,
                        principalTable: "OrthodonticDentalVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrthodonticDentalReferrals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrthodonticDentalVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Details = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrthodonticDentalReferrals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrthodonticDentalReferrals_OrthodonticDentalVersions_Orthod~",
                        column: x => x.OrthodonticDentalVersionId,
                        principalTable: "OrthodonticDentalVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrthodonticDentalReferrals_OrthodonticReferralSpecialties_C~",
                        column: x => x.Code,
                        principalTable: "OrthodonticReferralSpecialties",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "OrthodonticReferralSpecialties",
                columns: new[] { "Code", "Name" },
                values: new object[,]
                {
                    { "ENDODONTICS", "Endodoncia" },
                    { "ENT", "Otorrinolaringología" },
                    { "OPERATIVE", "Operatoria" },
                    { "OTHER", "Otras" },
                    { "PERIODONTICS", "Periodoncia" },
                    { "PROSTHODONTICS", "Prótesis" },
                    { "SPEECH_THERAPY", "Foniatría / Terapia de lenguaje" },
                    { "SURGERY", "Cirugía" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticDentalArches_OrthodonticDentalVersionId_Arch",
                table: "OrthodonticDentalArches",
                columns: new[] { "OrthodonticDentalVersionId", "Arch" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticDentalRadiographs_OrthodonticDentalVersionId_Rad~",
                table: "OrthodonticDentalRadiographs",
                columns: new[] { "OrthodonticDentalVersionId", "RadiographId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticDentalRadiographs_RadiographId",
                table: "OrthodonticDentalRadiographs",
                column: "RadiographId");

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticDentalReferrals_Code",
                table: "OrthodonticDentalReferrals",
                column: "Code");

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticDentalReferrals_OrthodonticDentalVersionId_Code",
                table: "OrthodonticDentalReferrals",
                columns: new[] { "OrthodonticDentalVersionId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticDentalVersions_OrthodonticPlanId_PreviousVersion~",
                table: "OrthodonticDentalVersions",
                columns: new[] { "OrthodonticPlanId", "PreviousVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticDentalVersions_OrthodonticPlanId_Revision",
                table: "OrthodonticDentalVersions",
                columns: new[] { "OrthodonticPlanId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticDentalVersions_UpdatedByUserId",
                table: "OrthodonticDentalVersions",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticDentalWidths_DentalToothId",
                table: "OrthodonticDentalWidths",
                column: "DentalToothId");

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticDentalWidths_OrthodonticDentalVersionId_DentalTo~",
                table: "OrthodonticDentalWidths",
                columns: new[] { "OrthodonticDentalVersionId", "DentalToothId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrthodonticDentalArches");

            migrationBuilder.DropTable(
                name: "OrthodonticDentalRadiographs");

            migrationBuilder.DropTable(
                name: "OrthodonticDentalReferrals");

            migrationBuilder.DropTable(
                name: "OrthodonticDentalWidths");

            migrationBuilder.DropTable(
                name: "OrthodonticReferralSpecialties");

            migrationBuilder.DropTable(
                name: "OrthodonticDentalVersions");
        }
    }
}
