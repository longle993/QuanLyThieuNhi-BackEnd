using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyThieuNhi.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAndroidAttendance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AttendanceReceipts",
                columns: table => new
                {
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKeyHash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    Fingerprint = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    ResultJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceReceipts", x => new { x.ActorId, x.RequestKeyHash });
                });

            migrationBuilder.CreateTable(
                name: "AttendanceSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    YearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    OpensAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ClosesAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StudentAttendanceEnabled = table.Column<bool>(type: "bit", nullable: false),
                    CatechistAttendanceEnabled = table.Column<bool>(type: "bit", nullable: false),
                    Cancelled = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceSessions", x => x.Id);
                    table.CheckConstraint("CK_AttendanceSessions_Window", "[OpensAtUtc] < [ClosesAtUtc]");
                });

            migrationBuilder.CreateTable(
                name: "CatechistAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    YearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CatechistId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    UntilDate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatechistAssignments", x => x.Id);
                    table.CheckConstraint("CK_CatechistAssignments_Window", "[UntilDate] IS NULL OR [FromDate] < [UntilDate]");
                });

            migrationBuilder.CreateTable(
                name: "LegacyCheckInCredentials",
                columns: table => new
                {
                    TokenHash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    PersonType = table.Column<int>(type: "int", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ImportedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyCheckInCredentials", x => x.TokenHash);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceRoster",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonType = table.Column<int>(type: "int", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SaintName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FamilyName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    GivenName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Code = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRoster", x => new { x.SessionId, x.PersonType, x.PersonId });
                    table.ForeignKey(
                        name: "FK_AttendanceRoster_AttendanceSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "AttendanceSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonType = table.Column<int>(type: "int", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceRecords_AttendanceRoster_SessionId_PersonType_PersonId",
                        columns: x => new { x.SessionId, x.PersonType, x.PersonId },
                        principalTable: "AttendanceRoster",
                        principalColumns: new[] { "SessionId", "PersonType", "PersonId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceAudits",
                columns: table => new
                {
                    RecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Method = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceAudits", x => x.RecordId);
                    table.ForeignKey(
                        name: "FK_AttendanceAudits_AttendanceRecords_RecordId",
                        column: x => x.RecordId,
                        principalTable: "AttendanceRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_SessionId_PersonType_PersonId",
                table: "AttendanceRecords",
                columns: new[] { "SessionId", "PersonType", "PersonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceSessions_ClassId_OpensAtUtc_ClosesAtUtc",
                table: "AttendanceSessions",
                columns: new[] { "ClassId", "OpensAtUtc", "ClosesAtUtc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceSessions_YearId_Date",
                table: "AttendanceSessions",
                columns: new[] { "YearId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_CatechistAssignments_CatechistId_YearId_ClassId_FromDate_UntilDate",
                table: "CatechistAssignments",
                columns: new[] { "CatechistId", "YearId", "ClassId", "FromDate", "UntilDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttendanceAudits");

            migrationBuilder.DropTable(
                name: "AttendanceReceipts");

            migrationBuilder.DropTable(
                name: "CatechistAssignments");

            migrationBuilder.DropTable(
                name: "LegacyCheckInCredentials");

            migrationBuilder.DropTable(
                name: "AttendanceRecords");

            migrationBuilder.DropTable(
                name: "AttendanceRoster");

            migrationBuilder.DropTable(
                name: "AttendanceSessions");
        }
    }
}
