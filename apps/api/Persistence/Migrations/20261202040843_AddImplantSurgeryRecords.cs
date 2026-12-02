using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicaRamirez.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddImplantSurgeryRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ImplantSurgeryPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImplantSurgeryPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImplantSurgeryPlans_PatientProfiles_PatientProfileId",
                        column: x => x.PatientProfileId,
                        principalTable: "PatientProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImplantSurgeryVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImplantSurgeryPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    PreviousVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConsultationReason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    SurgicalPlan = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    ProstheticPlan = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    SurgeryType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    SurgeryDescription = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    AuthorizationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    SurgeryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ConsentDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ConsentAccepted = table.Column<bool>(type: "boolean", nullable: true),
                    RecordsUseAccepted = table.Column<bool>(type: "boolean", nullable: true),
                    AdditionalProceduresAccepted = table.Column<bool>(type: "boolean", nullable: true),
                    ConsentTextVersion = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImplantSurgeryVersions", x => x.Id);
                    table.CheckConstraint("CK_ImplantSurgeryVersions_Revision", "\"Revision\" > 0");
                    table.ForeignKey(
                        name: "FK_ImplantSurgeryVersions_ImplantSurgeryPlans_ImplantSurgeryPl~",
                        column: x => x.ImplantSurgeryPlanId,
                        principalTable: "ImplantSurgeryPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImplantSurgeryVersions_ImplantSurgeryVersions_PreviousVersi~",
                        column: x => x.PreviousVersionId,
                        principalTable: "ImplantSurgeryVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImplantSurgeryVersions_Users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImplantSurgeryFollowUps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImplantSurgeryVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Procedure = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    ResponsibleDoctorId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResponsibleName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImplantSurgeryFollowUps", x => x.Id);
                    table.CheckConstraint("CK_ImplantSurgeryFollowUps_Domain", "length(btrim(\"Procedure\")) > 0 AND length(btrim(\"ResponsibleName\")) > 0 AND \"DisplayOrder\" >= 0");
                    table.ForeignKey(
                        name: "FK_ImplantSurgeryFollowUps_DoctorProfiles_ResponsibleDoctorId",
                        column: x => x.ResponsibleDoctorId,
                        principalTable: "DoctorProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImplantSurgeryFollowUps_ImplantSurgeryVersions_ImplantSurge~",
                        column: x => x.ImplantSurgeryVersionId,
                        principalTable: "ImplantSurgeryVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImplantSurgerySignatures",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImplantSurgeryVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SignedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Image = table.Column<byte[]>(type: "bytea", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImplantSurgerySignatures", x => x.Id);
                    table.CheckConstraint("CK_ImplantSurgerySignatures_Role", "\"Role\" IN ('PATIENT','PROFESSIONAL','APPROVER') AND length(btrim(\"SignedName\")) > 0 AND (\"Image\" IS NULL OR octet_length(\"Image\") <= 131072)");
                    table.ForeignKey(
                        name: "FK_ImplantSurgerySignatures_ImplantSurgeryVersions_ImplantSurg~",
                        column: x => x.ImplantSurgeryVersionId,
                        principalTable: "ImplantSurgeryVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImplantSurgeryTeamMembers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImplantSurgeryVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DoctorId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImplantSurgeryTeamMembers", x => x.Id);
                    table.CheckConstraint("CK_ImplantSurgeryTeamMembers_Role", "\"Role\" IN ('LEAD_SURGEON','SECOND_SURGEON','ASSISTANT','CIRCULATING','APPROVER') AND length(btrim(\"Name\")) > 0");
                    table.ForeignKey(
                        name: "FK_ImplantSurgeryTeamMembers_DoctorProfiles_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "DoctorProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImplantSurgeryTeamMembers_ImplantSurgeryVersions_ImplantSur~",
                        column: x => x.ImplantSurgeryVersionId,
                        principalTable: "ImplantSurgeryVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ImplantSurgeryFollowUps_ImplantSurgeryVersionId_DisplayOrder",
                table: "ImplantSurgeryFollowUps",
                columns: new[] { "ImplantSurgeryVersionId", "DisplayOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImplantSurgeryFollowUps_ResponsibleDoctorId",
                table: "ImplantSurgeryFollowUps",
                column: "ResponsibleDoctorId");

            migrationBuilder.CreateIndex(
                name: "IX_ImplantSurgeryPlans_PatientProfileId",
                table: "ImplantSurgeryPlans",
                column: "PatientProfileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImplantSurgerySignatures_ImplantSurgeryVersionId_Role",
                table: "ImplantSurgerySignatures",
                columns: new[] { "ImplantSurgeryVersionId", "Role" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImplantSurgeryTeamMembers_DoctorId",
                table: "ImplantSurgeryTeamMembers",
                column: "DoctorId");

            migrationBuilder.CreateIndex(
                name: "IX_ImplantSurgeryTeamMembers_ImplantSurgeryVersionId_Role",
                table: "ImplantSurgeryTeamMembers",
                columns: new[] { "ImplantSurgeryVersionId", "Role" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImplantSurgeryVersions_ImplantSurgeryPlanId_Revision",
                table: "ImplantSurgeryVersions",
                columns: new[] { "ImplantSurgeryPlanId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImplantSurgeryVersions_PreviousVersionId",
                table: "ImplantSurgeryVersions",
                column: "PreviousVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_ImplantSurgeryVersions_UpdatedByUserId",
                table: "ImplantSurgeryVersions",
                column: "UpdatedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImplantSurgeryFollowUps");

            migrationBuilder.DropTable(
                name: "ImplantSurgerySignatures");

            migrationBuilder.DropTable(
                name: "ImplantSurgeryTeamMembers");

            migrationBuilder.DropTable(
                name: "ImplantSurgeryVersions");

            migrationBuilder.DropTable(
                name: "ImplantSurgeryPlans");
        }
    }
}
