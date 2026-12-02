using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ClinicaRamirez.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrthodonticFacialAssessment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrthodonticMedicalConditions",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrthodonticMedicalConditions", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "OrthodonticPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrthodonticPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrthodonticPlans_PatientProfiles_PatientProfileId",
                        column: x => x.PatientProfileId,
                        principalTable: "PatientProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrthodonticVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrthodonticPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    PreviousVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    MedicalHistoryReviewId = table.Column<Guid>(type: "uuid", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    OrthodonticReason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    HeightM = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    WeightKg = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    FamilyOrthodonticTreatment = table.Column<bool>(type: "boolean", nullable: true),
                    FacialResemblance = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    BrothersCount = table.Column<int>(type: "integer", nullable: true),
                    SistersCount = table.Column<int>(type: "integer", nullable: true),
                    MedicalTreatmentDetails = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    MenarcheAge = table.Column<int>(type: "integer", nullable: true),
                    VoiceChanged = table.Column<bool>(type: "boolean", nullable: true),
                    VoiceChangeDetails = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CephalicProportion = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    UpperThirdPercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    MiddleThirdPercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    LowerThirdPercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    FacialSymmetry = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: true),
                    FacialConvexity = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: true),
                    FacialDivergence = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    LipPosture = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    PerioralMuscleTone = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: true),
                    NoseType = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: true),
                    MouthOpeningMm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    MandibularDeviation = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    MandibularDeviationMm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    AsymmetryCorrespondence = table.Column<bool>(type: "boolean", nullable: true),
                    UpperDentalMidline = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: true),
                    LowerDentalMidline = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: true),
                    RcOcDiscrepancy = table.Column<bool>(type: "boolean", nullable: true),
                    RcOcMagnitudeMm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrthodonticVersions", x => x.Id);
                    table.UniqueConstraint("AK_OrthodonticVersions_OrthodonticPlanId_Id", x => new { x.OrthodonticPlanId, x.Id });
                    table.CheckConstraint("CK_OrthodonticVersions_CephalicProportion", "\"CephalicProportion\" IS NULL OR \"CephalicProportion\" IN ('MESOCEPHALIC','BRACHYCEPHALIC','DOLICHOCEPHALIC')");
                    table.CheckConstraint("CK_OrthodonticVersions_Dates", "\"StartDate\" IS NULL OR \"EndDate\" IS NULL OR \"EndDate\" >= \"StartDate\"");
                    table.CheckConstraint("CK_OrthodonticVersions_FacialConvexity", "\"FacialConvexity\" IS NULL OR \"FacialConvexity\" IN ('ORTHOGNATHIC','CONCAVE','CONVEX')");
                    table.CheckConstraint("CK_OrthodonticVersions_FacialDivergence", "\"FacialDivergence\" IS NULL OR \"FacialDivergence\" IN ('STRAIGHT','ANTERIOR','POSTERIOR')");
                    table.CheckConstraint("CK_OrthodonticVersions_FacialResemblance", "\"FacialResemblance\" IS NULL OR \"FacialResemblance\" IN ('FATHER','MOTHER','OTHER')");
                    table.CheckConstraint("CK_OrthodonticVersions_FacialSymmetry", "\"FacialSymmetry\" IS NULL OR \"FacialSymmetry\" IN ('SYMMETRIC','ASYMMETRIC')");
                    table.CheckConstraint("CK_OrthodonticVersions_LipPosture", "\"LipPosture\" IS NULL OR \"LipPosture\" IN ('COMPETENT','INCOMPETENT','NORMAL','LOWER_PROTRUSIVE','LOWER_EVERTED','UPPER_EVERTED','SHORT_UPPER','TONGUE_INTERPOSITION','BIPROTRUSIVE')");
                    table.CheckConstraint("CK_OrthodonticVersions_LowerDentalMidline", "\"LowerDentalMidline\" IS NULL OR \"LowerDentalMidline\" IN ('COINCIDES','RIGHT','LEFT')");
                    table.CheckConstraint("CK_OrthodonticVersions_MandibularDeviation", "\"MandibularDeviation\" IS NULL OR \"MandibularDeviation\" IN ('NONE','RIGHT','LEFT')");
                    table.CheckConstraint("CK_OrthodonticVersions_Measures", "(\"HeightM\" IS NULL OR \"HeightM\" BETWEEN 0.3 AND 2.5) AND (\"WeightKg\" IS NULL OR \"WeightKg\" BETWEEN 1 AND 400) AND (\"BrothersCount\" IS NULL OR \"BrothersCount\" BETWEEN 0 AND 50) AND (\"SistersCount\" IS NULL OR \"SistersCount\" BETWEEN 0 AND 50) AND (\"MenarcheAge\" IS NULL OR \"MenarcheAge\" BETWEEN 1 AND 30) AND (\"UpperThirdPercent\" IS NULL OR \"UpperThirdPercent\" BETWEEN 0 AND 100) AND (\"MiddleThirdPercent\" IS NULL OR \"MiddleThirdPercent\" BETWEEN 0 AND 100) AND (\"LowerThirdPercent\" IS NULL OR \"LowerThirdPercent\" BETWEEN 0 AND 100) AND (\"MouthOpeningMm\" IS NULL OR \"MouthOpeningMm\" BETWEEN 0 AND 100) AND (\"MandibularDeviationMm\" IS NULL OR \"MandibularDeviationMm\" BETWEEN 0 AND 30) AND (\"RcOcMagnitudeMm\" IS NULL OR \"RcOcMagnitudeMm\" BETWEEN 0 AND 30)");
                    table.CheckConstraint("CK_OrthodonticVersions_NoseType", "\"NoseType\" IS NULL OR \"NoseType\" IN ('PROMINENT','SMALL','LARGE','POST_SURGERY')");
                    table.CheckConstraint("CK_OrthodonticVersions_PerioralMuscleTone", "\"PerioralMuscleTone\" IS NULL OR \"PerioralMuscleTone\" IN ('NORMAL','HYPOTONIC','HYPERTONIC')");
                    table.CheckConstraint("CK_OrthodonticVersions_Revision", "\"Revision\" > 0");
                    table.CheckConstraint("CK_OrthodonticVersions_UpperDentalMidline", "\"UpperDentalMidline\" IS NULL OR \"UpperDentalMidline\" IN ('COINCIDES','RIGHT','LEFT')");
                    table.ForeignKey(
                        name: "FK_OrthodonticVersions_OrthodonticPlans_OrthodonticPlanId",
                        column: x => x.OrthodonticPlanId,
                        principalTable: "OrthodonticPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrthodonticVersions_OrthodonticVersions_OrthodonticPlanId_P~",
                        columns: x => new { x.OrthodonticPlanId, x.PreviousVersionId },
                        principalTable: "OrthodonticVersions",
                        principalColumns: new[] { "OrthodonticPlanId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrthodonticVersions_PatientMedicalHistoryReviews_MedicalHis~",
                        column: x => x.MedicalHistoryReviewId,
                        principalTable: "PatientMedicalHistoryReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrthodonticVersions_Users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrthodonticMedicalAnswers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrthodonticVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Answer = table.Column<bool>(type: "boolean", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrthodonticMedicalAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrthodonticMedicalAnswers_OrthodonticMedicalConditions_Code",
                        column: x => x.Code,
                        principalTable: "OrthodonticMedicalConditions",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrthodonticMedicalAnswers_OrthodonticVersions_OrthodonticVe~",
                        column: x => x.OrthodonticVersionId,
                        principalTable: "OrthodonticVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrthodonticRelatives",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrthodonticVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    HeightM = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrthodonticRelatives", x => x.Id);
                    table.CheckConstraint("CK_OrthodonticRelatives_Domain", "\"Role\" IN ('FATHER','MOTHER') AND (\"HeightM\" IS NULL OR \"HeightM\" BETWEEN 0.3 AND 2.5)");
                    table.ForeignKey(
                        name: "FK_OrthodonticRelatives_OrthodonticVersions_OrthodonticVersion~",
                        column: x => x.OrthodonticVersionId,
                        principalTable: "OrthodonticVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "OrthodonticMedicalConditions",
                columns: new[] { "Code", "Name" },
                values: new object[,]
                {
                    { "ALLERGIES", "Alergias" },
                    { "CHICKENPOX", "Varicela" },
                    { "DIABETES", "Diabetes" },
                    { "DIPHTHERIA", "Difteria" },
                    { "HEPATITIS", "Hepatitis" },
                    { "MEASLES", "Sarampión" },
                    { "MUMPS", "Parotiditis (paperas)" },
                    { "RHEUMATIC_FEVER", "Fiebre reumática" },
                    { "SCARLET_FEVER", "Escarlatina" },
                    { "TETANUS", "Tétanos" },
                    { "TUBERCULOSIS", "Tuberculosis" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticMedicalAnswers_Code",
                table: "OrthodonticMedicalAnswers",
                column: "Code");

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticMedicalAnswers_OrthodonticVersionId_Code",
                table: "OrthodonticMedicalAnswers",
                columns: new[] { "OrthodonticVersionId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticPlans_PatientProfileId",
                table: "OrthodonticPlans",
                column: "PatientProfileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticRelatives_OrthodonticVersionId_Role",
                table: "OrthodonticRelatives",
                columns: new[] { "OrthodonticVersionId", "Role" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticVersions_MedicalHistoryReviewId",
                table: "OrthodonticVersions",
                column: "MedicalHistoryReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticVersions_OrthodonticPlanId_PreviousVersionId",
                table: "OrthodonticVersions",
                columns: new[] { "OrthodonticPlanId", "PreviousVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticVersions_OrthodonticPlanId_Revision",
                table: "OrthodonticVersions",
                columns: new[] { "OrthodonticPlanId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrthodonticVersions_UpdatedByUserId",
                table: "OrthodonticVersions",
                column: "UpdatedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrthodonticMedicalAnswers");

            migrationBuilder.DropTable(
                name: "OrthodonticRelatives");

            migrationBuilder.DropTable(
                name: "OrthodonticMedicalConditions");

            migrationBuilder.DropTable(
                name: "OrthodonticVersions");

            migrationBuilder.DropTable(
                name: "OrthodonticPlans");
        }
    }
}
