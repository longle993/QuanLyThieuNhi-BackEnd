using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyThieuNhi.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNamHocAndGhiDanh : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC(N'
                    IF EXISTS (SELECT 1 FROM dbo.Lops WHERE DATALENGTH(TenLop) > 100)
                        THROW 51000, ''A legacy class name exceeds 50 characters. Correct it before migrating.'', 1;

                    IF EXISTS (
                        SELECT 1 FROM dbo.Lops
                        GROUP BY PhanNganh, CAST(TenLop AS nvarchar(50))
                        HAVING COUNT(*) > 1
                    )
                        THROW 51001, ''Legacy classes have duplicate names in the same branch. Resolve duplicates before migrating.'', 1;
                ');
                """);

            migrationBuilder.AlterColumn<string>(
                name: "TenLop",
                table: "Lops",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<Guid>(
                name: "NamHocId",
                table: "Lops",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "NamHocs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenNamHoc = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TuNgay = table.Column<DateOnly>(type: "date", nullable: false),
                    DenNgay = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NamHocs", x => x.Id);
                    table.CheckConstraint("CK_NamHocs_Ngay", "[TuNgay] <= [DenNgay]");
                });

            migrationBuilder.Sql("""
                EXEC(N'
                    DECLARE @NamHocId uniqueidentifier = ''ccceab82-1fd0-4ba4-af08-dae3cb5d5f76'';
                    DECLARE @Now datetime2 = SYSUTCDATETIME();
                    INSERT INTO dbo.NamHocs (Id, TenNamHoc, TuNgay, DenNgay, Status, CreatedAt, UpdatedAt)
                    VALUES (@NamHocId, N''2025–2026'', ''2025-09-01'', ''2026-07-01'', 1, @Now, @Now);
                    UPDATE dbo.Lops SET NamHocId = @NamHocId;
                ');
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "NamHocId",
                table: "Lops",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Lops_Id_NamHocId",
                table: "Lops",
                columns: new[] { "Id", "NamHocId" });

            migrationBuilder.CreateTable(
                name: "GhiDanhs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ThieuNhiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LopId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NamHocId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GhiDanhs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GhiDanhs_Lops_LopId_NamHocId",
                        columns: x => new { x.LopId, x.NamHocId },
                        principalTable: "Lops",
                        principalColumns: new[] { "Id", "NamHocId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GhiDanhs_NamHocs_NamHocId",
                        column: x => x.NamHocId,
                        principalTable: "NamHocs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GhiDanhs_ThieuNhis_ThieuNhiId",
                        column: x => x.ThieuNhiId,
                        principalTable: "ThieuNhis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                EXEC(N'
                    INSERT INTO dbo.GhiDanhs (Id, ThieuNhiId, LopId, NamHocId, Status, CreatedAt, UpdatedAt)
                    SELECT NEWID(), thieuNhi.Id, lop.Id, lop.NamHocId, thieuNhi.Status, thieuNhi.CreatedAt, thieuNhi.UpdatedAt
                    FROM dbo.ThieuNhis AS thieuNhi
                    JOIN dbo.Lops AS lop ON lop.Id = thieuNhi.LopId;

                    IF (SELECT COUNT_BIG(*) FROM dbo.GhiDanhs) <> (SELECT COUNT_BIG(*) FROM dbo.ThieuNhis)
                        THROW 51002, ''A legacy child could not be enrolled. The original class links were kept.'', 1;
                ');
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_ThieuNhis_Lops_LopId",
                table: "ThieuNhis");

            migrationBuilder.DropIndex(
                name: "IX_ThieuNhis_LopId",
                table: "ThieuNhis");

            migrationBuilder.DropColumn(
                name: "LopId",
                table: "ThieuNhis");

            migrationBuilder.CreateIndex(
                name: "IX_Lops_NamHocId_PhanNganh_TenLop",
                table: "Lops",
                columns: new[] { "NamHocId", "PhanNganh", "TenLop" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GhiDanhs_LopId_NamHocId",
                table: "GhiDanhs",
                columns: new[] { "LopId", "NamHocId" });

            migrationBuilder.CreateIndex(
                name: "IX_GhiDanhs_NamHocId",
                table: "GhiDanhs",
                column: "NamHocId");

            migrationBuilder.CreateIndex(
                name: "IX_GhiDanhs_ThieuNhiId_NamHocId",
                table: "GhiDanhs",
                columns: new[] { "ThieuNhiId", "NamHocId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Lops_NamHocs_NamHocId",
                table: "Lops",
                column: "NamHocId",
                principalTable: "NamHocs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC(N'
                    IF (SELECT COUNT(*) FROM dbo.NamHocs) > 1
                       OR EXISTS (
                           SELECT 1
                           FROM dbo.ThieuNhis AS thieuNhi
                           LEFT JOIN dbo.GhiDanhs AS ghiDanh ON ghiDanh.ThieuNhiId = thieuNhi.Id
                           GROUP BY thieuNhi.Id
                           HAVING COUNT(ghiDanh.Id) <> 1
                       )
                        THROW 51003, ''Downgrade would lose school-year or enrollment data.'', 1;
                ');
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "LopId",
                table: "ThieuNhis",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql("""
                EXEC(N'
                    UPDATE thieuNhi
                    SET LopId = ghiDanh.LopId
                    FROM dbo.ThieuNhis AS thieuNhi
                    JOIN dbo.GhiDanhs AS ghiDanh ON ghiDanh.ThieuNhiId = thieuNhi.Id;
                ');
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "LopId",
                table: "ThieuNhis",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.DropForeignKey(
                name: "FK_Lops_NamHocs_NamHocId",
                table: "Lops");

            migrationBuilder.DropTable(
                name: "GhiDanhs");

            migrationBuilder.DropTable(
                name: "NamHocs");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Lops_Id_NamHocId",
                table: "Lops");

            migrationBuilder.DropIndex(
                name: "IX_Lops_NamHocId_PhanNganh_TenLop",
                table: "Lops");

            migrationBuilder.DropColumn(
                name: "NamHocId",
                table: "Lops");

            migrationBuilder.AlterColumn<string>(
                name: "TenLop",
                table: "Lops",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.CreateIndex(
                name: "IX_ThieuNhis_LopId",
                table: "ThieuNhis",
                column: "LopId");

            migrationBuilder.AddForeignKey(
                name: "FK_ThieuNhis_Lops_LopId",
                table: "ThieuNhis",
                column: "LopId",
                principalTable: "Lops",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
