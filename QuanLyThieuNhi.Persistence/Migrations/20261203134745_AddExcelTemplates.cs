using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyThieuNhi.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExcelTemplates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExcelTemplates",
                columns: table => new
                {
                    Direction = table.Column<int>(type: "int", nullable: false),
                    Resource = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExcelTemplates", x => new { x.Direction, x.Resource, x.TemplateId });
                });

            migrationBuilder.InsertData(
                table: "ExcelTemplates",
                columns: new[] { "Direction", "Resource", "TemplateId", "Version", "Hash" },
                values: new object[,]
                {
                    { 0, 0, "003", 1, "89AEF47DDDC0437BEF44533943E244DBB9E973B258EF7D8EC0007BE578BC37E7" },
                    { 0, 1, "001", 1, "DBFD90E9BA05C65496436BCF26846A99BE8CE2812C81AA540084E4B7EE276376" },
                    { 0, 2, "002", 1, "DF31CF5AF646E5A55473DD8FEFA25D6F1D1CC076D3B1EF55BC5F3A9F9E923886" },
                    { 1, 0, "003", 1, "89ED45307F3B021766776FC2553E63CB697A985B5C41BA32982206D653803857" },
                    { 1, 1, "001", 1, "8E477AD9C5A93B940DD3C3C9C337EF7E9B8C45D0D9F47DB4DC6E4A66FEFEF418" },
                    { 1, 2, "002", 1, "100409A3BB3020A1E973E98B61E4AC9BB4A82B1E816122AB807F21AE3A719EDC" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExcelTemplates");
        }
    }
}
