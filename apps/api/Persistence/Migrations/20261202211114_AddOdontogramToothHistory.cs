using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicaRamirez.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOdontogramToothHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OdontogramToothChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OdontogramExamId = table.Column<Guid>(type: "uuid", nullable: false),
                    DentalToothId = table.Column<int>(type: "integer", nullable: false),
                    ExamRevision = table.Column<int>(type: "integer", nullable: false),
                    RecordedByDoctorProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Action = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    ExamStatus = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OdontogramToothChanges", x => x.Id);
                    table.CheckConstraint("CK_OdontogramToothChanges_Action", "\"Action\" IN ('CHANGED','REMOVED','NO_CHANGE')");
                    table.CheckConstraint("CK_OdontogramToothChanges_Revision", "\"ExamRevision\" > 0");
                    table.ForeignKey(
                        name: "FK_OdontogramToothChanges_DentalTeeth_DentalToothId",
                        column: x => x.DentalToothId,
                        principalTable: "DentalTeeth",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OdontogramToothChanges_DoctorProfiles_RecordedByDoctorProfi~",
                        column: x => x.RecordedByDoctorProfileId,
                        principalTable: "DoctorProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OdontogramToothChanges_OdontogramExams_OdontogramExamId",
                        column: x => x.OdontogramExamId,
                        principalTable: "OdontogramExams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OdontogramToothChanges_Users_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OdontogramToothChangeFindings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ToothChangeId = table.Column<Guid>(type: "uuid", nullable: false),
                    State = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    FindingTypeId = table.Column<int>(type: "integer", nullable: false),
                    Observation = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OdontogramToothChangeFindings", x => x.Id);
                    table.CheckConstraint("CK_ToothChangeFindings_State", "\"State\" IN ('BEFORE','AFTER')");
                    table.ForeignKey(
                        name: "FK_OdontogramToothChangeFindings_OdontogramFindingTypes_Findin~",
                        column: x => x.FindingTypeId,
                        principalTable: "OdontogramFindingTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OdontogramToothChangeFindings_OdontogramToothChanges_ToothC~",
                        column: x => x.ToothChangeId,
                        principalTable: "OdontogramToothChanges",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OdontogramToothChangeSurfaces",
                columns: table => new
                {
                    ToothChangeFindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    DentalSurfaceId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OdontogramToothChangeSurfaces", x => new { x.ToothChangeFindingId, x.DentalSurfaceId });
                    table.ForeignKey(
                        name: "FK_OdontogramToothChangeSurfaces_DentalSurfaces_DentalSurfaceId",
                        column: x => x.DentalSurfaceId,
                        principalTable: "DentalSurfaces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OdontogramToothChangeSurfaces_OdontogramToothChangeFindings~",
                        column: x => x.ToothChangeFindingId,
                        principalTable: "OdontogramToothChangeFindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OdontogramToothChangeFindings_FindingTypeId",
                table: "OdontogramToothChangeFindings",
                column: "FindingTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_OdontogramToothChangeFindings_ToothChangeId_State_DisplayOr~",
                table: "OdontogramToothChangeFindings",
                columns: new[] { "ToothChangeId", "State", "DisplayOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OdontogramToothChanges_DentalToothId_RecordedAt",
                table: "OdontogramToothChanges",
                columns: new[] { "DentalToothId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_OdontogramToothChanges_OdontogramExamId_DentalToothId_ExamR~",
                table: "OdontogramToothChanges",
                columns: new[] { "OdontogramExamId", "DentalToothId", "ExamRevision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OdontogramToothChanges_RecordedByDoctorProfileId",
                table: "OdontogramToothChanges",
                column: "RecordedByDoctorProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_OdontogramToothChanges_RecordedByUserId",
                table: "OdontogramToothChanges",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_OdontogramToothChangeSurfaces_DentalSurfaceId",
                table: "OdontogramToothChangeSurfaces",
                column: "DentalSurfaceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OdontogramToothChangeSurfaces");

            migrationBuilder.DropTable(
                name: "OdontogramToothChangeFindings");

            migrationBuilder.DropTable(
                name: "OdontogramToothChanges");
        }
    }
}
