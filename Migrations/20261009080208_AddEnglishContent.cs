using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class AddEnglishContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentEn",
                table: "News",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SummaryEn",
                table: "News",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TitleEn",
                table: "News",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DescriptionEn",
                table: "Jobs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequirementsEn",
                table: "Jobs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SalaryRangeEn",
                table: "Jobs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TitleEn",
                table: "Jobs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Jobs",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DescriptionEn", "RequirementsEn", "SalaryRangeEn", "TitleEn" },
                values: new object[] { "Build web applications with ASP.NET Core", "2 years of C# experience", "15-25 million VND", ".NET Developer" });

            migrationBuilder.UpdateData(
                table: "Jobs",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "DescriptionEn", "RequirementsEn", "SalaryRangeEn", "TitleEn" },
                values: new object[] { "Design product interfaces", "Proficient in Figma", "12-18 million VND", "UI/UX Designer" });

            migrationBuilder.UpdateData(
                table: "News",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ContentEn", "SummaryEn", "TitleEn" },
                values: new object[] { "Details about the new office...", "We have just opened our second office", "We are opening a new office in District 1" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContentEn",
                table: "News");

            migrationBuilder.DropColumn(
                name: "SummaryEn",
                table: "News");

            migrationBuilder.DropColumn(
                name: "TitleEn",
                table: "News");

            migrationBuilder.DropColumn(
                name: "DescriptionEn",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "RequirementsEn",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "SalaryRangeEn",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "TitleEn",
                table: "Jobs");
        }
    }
}
