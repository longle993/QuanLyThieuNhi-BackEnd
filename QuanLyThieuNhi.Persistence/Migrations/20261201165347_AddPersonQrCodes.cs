using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyThieuNhi.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPersonQrCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PersonQrCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GiaoLyVienId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ThieuNhiId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Code = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonQrCodes", x => x.Id);
                    table.CheckConstraint("CK_PersonQrCodes_ExactlyOneOwner", "([GiaoLyVienId] IS NULL AND [ThieuNhiId] IS NOT NULL) OR ([GiaoLyVienId] IS NOT NULL AND [ThieuNhiId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_PersonQrCodes_GiaoLyViens_GiaoLyVienId",
                        column: x => x.GiaoLyVienId,
                        principalTable: "GiaoLyViens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PersonQrCodes_ThieuNhis_ThieuNhiId",
                        column: x => x.ThieuNhiId,
                        principalTable: "ThieuNhis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PersonQrCodes_Code",
                table: "PersonQrCodes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PersonQrCodes_GiaoLyVienId",
                table: "PersonQrCodes",
                column: "GiaoLyVienId",
                unique: true,
                filter: "[GiaoLyVienId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PersonQrCodes_ThieuNhiId",
                table: "PersonQrCodes",
                column: "ThieuNhiId",
                unique: true,
                filter: "[ThieuNhiId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PersonQrCodes");
        }
    }
}
