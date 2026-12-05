using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyThieuNhi.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LimitCatechistNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Keep writes excluded from the preflight through the column changes.
            migrationBuilder.Sql("""
                IF EXISTS (
                    SELECT 1
                    FROM [GiaoLyViens] WITH (TABLOCKX, HOLDLOCK)
                    WHERE DATALENGTH([TenThanh]) > 100
                       OR DATALENGTH([HoTenDem]) > 100
                       OR DATALENGTH([Ten]) > 100
                )
                    THROW 51001, N'GiaoLyViens contains names that exceed nvarchar(50). Review the existing data before applying this migration.', 1;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "TenThanh",
                table: "GiaoLyViens",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Ten",
                table: "GiaoLyViens",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "HoTenDem",
                table: "GiaoLyViens",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "TenThanh",
                table: "GiaoLyViens",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Ten",
                table: "GiaoLyViens",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "HoTenDem",
                table: "GiaoLyViens",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);
        }
    }
}
