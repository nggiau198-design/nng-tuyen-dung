using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class AddHomeContentAndReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "Applications",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Rating",
                table: "Applications",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ChatQuestions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Text = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    NormalizedText = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Lang = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false),
                    FirstAskedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastAskedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsResolved = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatQuestions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HomeSlides",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Tag = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TagEn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TitleEn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DescriptionEn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomeSlides", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SiteTexts",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Vi = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    En = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteTexts", x => x.Key);
                });

            migrationBuilder.InsertData(
                table: "HomeSlides",
                columns: new[] { "Id", "Description", "DescriptionEn", "ImageUrl", "IsActive", "SortOrder", "Tag", "TagEn", "Title", "TitleEn" },
                values: new object[,]
                {
                    { 1, "Văn phòng hiện đại tại trung tâm, thiết kế để tập trung và sáng tạo.", "A modern downtown office designed for focus and creativity.", "/img/culture/office.jpg", true, 1, "Văn phòng", "Offices", "Không gian mở, ánh sáng tự nhiên", "Open space, natural light" },
                    { 2, "Những đội nhóm nhỏ, linh hoạt, được trao quyền để ra quyết định.", "Small, agile teams empowered to make decisions.", "/img/culture/team.jpg", true, 2, "Đội ngũ", "Team", "Cùng nhau giải bài toán khó", "Solving hard problems together" },
                    { 3, "Chia sẻ kiến thức nội bộ, workshop và ngân sách đào tạo hằng năm.", "Internal knowledge sharing, workshops and a yearly training budget.", "/img/culture/talk.jpg", true, 3, "Học hỏi", "Learning", "Tech talk mỗi thứ Sáu", "Tech talks every Friday" },
                    { 4, "Thưởng hiệu suất, vinh danh hằng quý và lộ trình thăng tiến rõ ràng.", "Performance bonuses, quarterly awards and a clear career path.", "/img/culture/recognition.jpg", true, 4, "Ghi nhận", "Recognition", "Mỗi thành công đều được ghi nhận", "Every success is recognized" },
                    { 5, "Du lịch hằng năm trong và ngoài nước cùng đồng nghiệp.", "Annual trips at home and abroad with your colleagues.", "/img/culture/trip.jpg", true, 5, "Kết nối", "Together", "Những chuyến đi đáng nhớ", "Memorable trips" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChatQuestions_NormalizedText_IsResolved",
                table: "ChatQuestions",
                columns: new[] { "NormalizedText", "IsResolved" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChatQuestions");

            migrationBuilder.DropTable(
                name: "HomeSlides");

            migrationBuilder.DropTable(
                name: "SiteTexts");

            migrationBuilder.DropColumn(
                name: "Note",
                table: "Applications");

            migrationBuilder.DropColumn(
                name: "Rating",
                table: "Applications");
        }
    }
}
