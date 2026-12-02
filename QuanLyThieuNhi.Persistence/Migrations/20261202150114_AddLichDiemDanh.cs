using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyThieuNhi.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLichDiemDanh : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LichDiemDanhs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    GioTu = table.Column<TimeOnly>(type: "time", nullable: false),
                    GioDen = table.Column<TimeOnly>(type: "time", nullable: false),
                    IsGiaoLyVien = table.Column<bool>(type: "bit", nullable: false),
                    IsThieuNhi = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichDiemDanhs", x => x.Id);
                    table.CheckConstraint("CK_LichDiemDanhs_DoiTuong", "[IsGiaoLyVien] = 1 OR [IsThieuNhi] = 1");
                    table.CheckConstraint("CK_LichDiemDanhs_Gio", "[GioTu] < [GioDen]");
                });

            migrationBuilder.CreateIndex(
                name: "IX_LichDiemDanhs_Ngay_GioTu",
                table: "LichDiemDanhs",
                columns: new[] { "Ngay", "GioTu" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LichDiemDanhs");
        }
    }
}
