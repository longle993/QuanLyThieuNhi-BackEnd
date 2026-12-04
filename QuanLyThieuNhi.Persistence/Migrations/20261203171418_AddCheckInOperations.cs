using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyThieuNhi.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCheckInOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AttendanceSessions_ClassId_OpensAtUtc_ClosesAtUtc",
                table: "AttendanceSessions");

            migrationBuilder.AddColumn<bool>(
                name: "ManuallyCancelled",
                table: "AttendanceSessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "OccurrenceDate",
                table: "AttendanceSessions",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WeeklySlotId",
                table: "AttendanceSessions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CheckedInAtUtc",
                table: "AttendanceRecords",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CheckedOutAtUtc",
                table: "AttendanceRecords",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Present",
                table: "AttendanceRecords",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAtUtc",
                table: "AttendanceRecords",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.Sql("""
                UPDATE AttendanceRecords
                SET Present = 1, CheckedInAtUtc = RecordedAtUtc, UpdatedAtUtc = RecordedAtUtc;
                UPDATE AttendanceSessions SET ManuallyCancelled = 1 WHERE Cancelled = 1;
                """);

            migrationBuilder.CreateTable(
                name: "AttendanceCorrectionAudits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonType = table.Column<int>(type: "int", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    BeforeJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AfterJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceCorrectionAudits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrectionAudits_AttendanceRecords_RecordId",
                        column: x => x.RecordId,
                        principalTable: "AttendanceRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceEnrollmentPeriods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    YearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    UntilDate = table.Column<DateOnly>(type: "date", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceEnrollmentPeriods", x => x.Id);
                    table.CheckConstraint("CK_AttendanceEnrollmentPeriods_Range", "[UntilDate] IS NULL OR [FromDate] < [UntilDate]");
                });

            migrationBuilder.CreateTable(
                name: "WeeklyAttendanceSlots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    YearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    UntilDate = table.Column<DateOnly>(type: "date", nullable: true),
                    OpensAt = table.Column<TimeOnly>(type: "time", nullable: false),
                    ClosesAt = table.Column<TimeOnly>(type: "time", nullable: false),
                    StudentAttendanceEnabled = table.Column<bool>(type: "bit", nullable: false),
                    CatechistAttendanceEnabled = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeeklyAttendanceSlots", x => x.Id);
                    table.CheckConstraint("CK_WeeklyAttendanceSlots_Ranges", "[OpensAt] < [ClosesAt] AND ([UntilDate] IS NULL OR [FromDate] < [UntilDate]) AND [DayOfWeek] BETWEEN 0 AND 6");
                });

            migrationBuilder.CreateTable(
                name: "WeeklyAttendanceExceptions",
                columns: table => new
                {
                    SlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Cancelled = table.Column<bool>(type: "bit", nullable: false),
                    OpensAt = table.Column<TimeOnly>(type: "time", nullable: true),
                    ClosesAt = table.Column<TimeOnly>(type: "time", nullable: true),
                    StudentAttendanceEnabled = table.Column<bool>(type: "bit", nullable: true),
                    CatechistAttendanceEnabled = table.Column<bool>(type: "bit", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeeklyAttendanceExceptions", x => new { x.SlotId, x.Date });
                    table.ForeignKey(
                        name: "FK_WeeklyAttendanceExceptions_WeeklyAttendanceSlots_SlotId",
                        column: x => x.SlotId,
                        principalTable: "WeeklyAttendanceSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceSessions_ClassId_OpensAtUtc_ClosesAtUtc",
                table: "AttendanceSessions",
                columns: new[] { "ClassId", "OpensAtUtc", "ClosesAtUtc" },
                unique: true,
                filter: "[Cancelled] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceSessions_WeeklySlotId_OccurrenceDate",
                table: "AttendanceSessions",
                columns: new[] { "WeeklySlotId", "OccurrenceDate" },
                unique: true,
                filter: "[WeeklySlotId] IS NOT NULL AND [OccurrenceDate] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AttendanceSessions_Occurrence",
                table: "AttendanceSessions",
                sql: "([WeeklySlotId] IS NULL AND [OccurrenceDate] IS NULL) OR ([WeeklySlotId] IS NOT NULL AND [OccurrenceDate] IS NOT NULL AND [OccurrenceDate] = [Date])");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AttendanceRecords_CheckTimes",
                table: "AttendanceRecords",
                sql: "([Present] = 1 AND [CheckedInAtUtc] IS NOT NULL AND ([CheckedOutAtUtc] IS NULL OR [CheckedOutAtUtc] >= [CheckedInAtUtc])) OR ([Present] = 0 AND [CheckedInAtUtc] IS NULL AND [CheckedOutAtUtc] IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrectionAudits_RecordId",
                table: "AttendanceCorrectionAudits",
                column: "RecordId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrectionAudits_SessionId_CreatedAtUtc",
                table: "AttendanceCorrectionAudits",
                columns: new[] { "SessionId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceEnrollmentPeriods_YearId_ClassId_FromDate",
                table: "AttendanceEnrollmentPeriods",
                columns: new[] { "YearId", "ClassId", "FromDate" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceEnrollmentPeriods_YearId_StudentId_FromDate",
                table: "AttendanceEnrollmentPeriods",
                columns: new[] { "YearId", "StudentId", "FromDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WeeklyAttendanceSlots_YearId_ClassId_DayOfWeek_FromDate",
                table: "WeeklyAttendanceSlots",
                columns: new[] { "YearId", "ClassId", "DayOfWeek", "FromDate" });

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceSessions_WeeklyAttendanceSlots_WeeklySlotId",
                table: "AttendanceSessions",
                column: "WeeklySlotId",
                principalTable: "WeeklyAttendanceSlots",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceSessions_WeeklyAttendanceSlots_WeeklySlotId",
                table: "AttendanceSessions");

            migrationBuilder.DropTable(
                name: "AttendanceCorrectionAudits");

            migrationBuilder.DropTable(
                name: "AttendanceEnrollmentPeriods");

            migrationBuilder.DropTable(
                name: "WeeklyAttendanceExceptions");

            migrationBuilder.DropTable(
                name: "WeeklyAttendanceSlots");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceSessions_ClassId_OpensAtUtc_ClosesAtUtc",
                table: "AttendanceSessions");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceSessions_WeeklySlotId_OccurrenceDate",
                table: "AttendanceSessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AttendanceSessions_Occurrence",
                table: "AttendanceSessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AttendanceRecords_CheckTimes",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "ManuallyCancelled",
                table: "AttendanceSessions");

            migrationBuilder.DropColumn(
                name: "OccurrenceDate",
                table: "AttendanceSessions");

            migrationBuilder.DropColumn(
                name: "WeeklySlotId",
                table: "AttendanceSessions");

            migrationBuilder.DropColumn(
                name: "CheckedInAtUtc",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "CheckedOutAtUtc",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "Present",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "AttendanceRecords");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceSessions_ClassId_OpensAtUtc_ClosesAtUtc",
                table: "AttendanceSessions",
                columns: new[] { "ClassId", "OpensAtUtc", "ClosesAtUtc" },
                unique: true);
        }
    }
}
