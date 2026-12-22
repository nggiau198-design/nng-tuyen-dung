using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class AddFaq : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Faqs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Question = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    QuestionEn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AnswerEn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Keywords = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Faqs", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Faqs",
                columns: new[] { "Id", "Answer", "AnswerEn", "IsActive", "Keywords", "Question", "QuestionEn", "SortOrder" },
                values: new object[,]
                {
                    { 1, "Bạn vào trang Việc làm, chọn vị trí phù hợp, điền họ tên, email và tải CV (PDF/Word, tối đa 10 MB) rồi bấm \"Nộp hồ sơ\". Chỉ mất khoảng 1 phút.", "Go to the Careers page, pick a role, fill in your name and email, upload your CV (PDF/Word, up to 10 MB) and click \"Submit application\". It takes about a minute.", true, "ứng tuyển, nộp hồ sơ, nộp cv, gửi cv, cách nộp, apply, application, submit, send cv", "Làm sao để ứng tuyển?", "How do I apply?", 1 },
                    { 2, "Bộ phận tuyển dụng sẽ phản hồi trong vòng 3–5 ngày làm việc kể từ khi bạn nộp hồ sơ, qua email hoặc điện thoại.", "Our recruiters reply within 3–5 working days after you apply, by email or phone.", true, "phản hồi, bao lâu, khi nào, kết quả, liên hệ lại, chờ, hear back, how long, response, reply, result, when", "Bao lâu thì tôi nhận được phản hồi?", "When will I hear back?", 2 },
                    { 3, "Gồm 4 bước: (1) Nộp hồ sơ online, (2) Sàng lọc & liên hệ, (3) Phỏng vấn với quản lý trực tiếp — online hoặc tại văn phòng, (4) Nhận offer & onboarding.", "Four steps: (1) apply online, (2) screening & contact, (3) interview with your future manager — online or at the office, (4) offer & onboarding.", true, "quy trình, các bước, phỏng vấn, vòng, process, steps, interview, stages", "Quy trình tuyển dụng gồm những bước nào?", "What is the hiring process?", 3 },
                    { 4, "Lương thưởng cạnh tranh, review 2 lần/năm, thưởng hiệu suất, bảo hiểm sức khỏe cao cấp, khám sức khỏe định kỳ, nghỉ phép linh hoạt, team building và du lịch hằng năm.", "Competitive pay with reviews twice a year, performance bonuses, premium health insurance, regular check-ups, flexible leave, team building and annual company trips.", true, "phúc lợi, chế độ, đãi ngộ, bảo hiểm, thưởng, nghỉ phép, du lịch, benefits, perks, insurance, bonus, leave, vacation", "Công ty có những phúc lợi gì?", "What benefits do you offer?", 4 },
                    { 5, "Có. Công ty áp dụng làm việc hybrid linh hoạt; số ngày làm tại văn phòng tùy theo vị trí và thỏa thuận với quản lý.", "Yes. We work flexibly in a hybrid model; office days depend on the role and your manager.", true, "hybrid, từ xa, remote, làm ở nhà, wfh, work from home, linh hoạt, flexible", "Có được làm việc hybrid hoặc từ xa không?", "Can I work hybrid or remotely?", 5 },
                    { 6, "NNG có văn phòng tại TP. Hồ Chí Minh, Hà Nội và Đà Nẵng. Địa điểm làm việc cụ thể được ghi trên từng tin tuyển dụng.", "NNG has offices in Ho Chi Minh City, Hanoi and Da Nang. Each job post shows its work location.", true, "văn phòng, địa chỉ, ở đâu, chi nhánh, office, offices, address, where, location", "Văn phòng công ty ở đâu?", "Where are your offices?", 6 },
                    { 7, "Mức lương được ghi trên từng tin tuyển dụng và có thể thương lượng theo năng lực, kinh nghiệm. Lương được review 2 lần mỗi năm.", "Each job post shows its salary range, negotiable based on skills and experience. Salaries are reviewed twice a year.", true, "lương, thu nhập, mức lương, bao nhiêu tiền, salary, pay, wage, compensation, income", "Mức lương như thế nào?", "What is the salary?", 7 },
                    { 8, "Có, chúng tôi tuyển thực tập sinh và fresher theo từng đợt. Bạn hãy theo dõi trang Việc làm và Tin tức để không bỏ lỡ.", "Yes, we hire interns and fresh graduates in batches. Keep an eye on the Careers and News pages.", true, "thực tập, thực tập sinh, fresher, sinh viên, mới ra trường, chưa có kinh nghiệm, intern, internship, graduate, student, no experience", "Công ty có tuyển thực tập sinh hoặc fresher không?", "Do you hire interns or fresh graduates?", 8 },
                    { 9, "Bạn có thể gửi email tới tuyendung@congty.vn hoặc gọi 028 9999 9999 (giờ hành chính).", "Email tuyendung@congty.vn or call 028 9999 9999 during office hours.", true, "liên hệ, email, số điện thoại, điện thoại, hotline, gọi, contact, phone, call, hr, recruiter", "Làm sao liên hệ bộ phận tuyển dụng?", "How can I contact the recruitment team?", 9 },
                    { 10, "Bạn chỉ cần nộp lại hồ sơ mới cho vị trí đó; bộ phận tuyển dụng sẽ xem hồ sơ gần nhất của bạn.", "Just submit a new application for the same role; our recruiters will review your latest one.", true, "sửa hồ sơ, nộp lại, cập nhật cv, đổi cv, thay cv, update, resubmit, change cv, edit application", "Tôi muốn sửa hoặc nộp lại hồ sơ thì làm sao?", "How do I update or resubmit my application?", 10 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Faqs");
        }
    }
}
