using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    public DbSet<Job> Jobs { get; set; }
    public DbSet<News> News { get; set; }
    public DbSet<JobApplication> Applications { get; set; }
    public DbSet<AdminUser> AdminUsers { get; set; }
    public DbSet<Faq> Faqs { get; set; }
    public DbSet<SiteText> SiteTexts { get; set; }
    public DbSet<HomeSlide> HomeSlides { get; set; }
    public DbSet<ChatQuestion> ChatQuestions { get; set; }
    public DbSet<WorkTask> WorkTasks { get; set; }
    public DbSet<TaskComment> TaskComments { get; set; }
    public DbSet<KpiTarget> KpiTargets { get; set; }
    public DbSet<Interview> Interviews { get; set; }

    // Fixed seed timestamps (match the existing migrations) so new migrations don't re-seed them
    private static readonly DateTime SeedTime = new DateTime(2026, 5, 9, 15, 22, 28, 733);

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AdminUser>().HasIndex(u => u.Username).IsUnique();
        b.Entity<AdminUser>().Property(u => u.Username).HasMaxLength(64);

        b.Entity<Job>().HasData(
            new Job
            {
                Id = 1,
                Title = "Lập trình viên .NET",
                Department = "IT",
                Location = "Hồ Chí Minh",
                SalaryRange = "15-25 triệu",
                Description = "Phát triển web ASP.NET Core",
                Requirements = "2 năm kinh nghiệm C#",
                TitleEn = ".NET Developer",
                SalaryRangeEn = "15-25 million VND",
                DescriptionEn = "Build web applications with ASP.NET Core",
                RequirementsEn = "2 years of C# experience",
                Deadline = new DateTime(2025, 12, 31),
                CreatedAt = SeedTime.AddTicks(2485)
            },
            new Job
            {
                Id = 2,
                Title = "UI/UX Designer",
                Department = "Design",
                Location = "Hà Nội",
                SalaryRange = "12-18 triệu",
                Description = "Thiết kế giao diện sản phẩm",
                Requirements = "Thành thạo Figma",
                TitleEn = "UI/UX Designer",
                SalaryRangeEn = "12-18 million VND",
                DescriptionEn = "Design product interfaces",
                RequirementsEn = "Proficient in Figma",
                Deadline = new DateTime(2025, 11, 30),
                CreatedAt = SeedTime.AddTicks(2504)
            }
        );

        b.Entity<ChatQuestion>().HasIndex(q => new { q.NormalizedText, q.IsResolved });

        // Tasks & KPI. People are never deleted (only deactivated), so user links don't cascade.
        b.Entity<AdminUser>().Property(u => u.Role).HasMaxLength(20);
        b.Entity<WorkTask>().HasOne(t => t.Assignee).WithMany().HasForeignKey(t => t.AssigneeId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<WorkTask>().HasOne(t => t.CreatedBy).WithMany().HasForeignKey(t => t.CreatedById).OnDelete(DeleteBehavior.Restrict);
        b.Entity<WorkTask>().HasOne(t => t.Job).WithMany().HasForeignKey(t => t.JobId).OnDelete(DeleteBehavior.ClientSetNull);
        b.Entity<WorkTask>().HasIndex(t => new { t.AssigneeId, t.Status });
        b.Entity<WorkTask>().HasIndex(t => t.DueDate);
        b.Entity<TaskComment>().HasOne(c => c.Task).WithMany(t => t.Comments).HasForeignKey(c => c.TaskId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<TaskComment>().HasOne(c => c.Author).WithMany().HasForeignKey(c => c.AuthorId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<KpiTarget>().HasOne(k => k.User).WithMany().HasForeignKey(k => k.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<KpiTarget>().HasIndex(k => new { k.UserId, k.Period });
        b.Entity<KpiTarget>().Property(k => k.TargetValue).HasPrecision(18, 2);
        b.Entity<KpiTarget>().Property(k => k.ActualValue).HasPrecision(18, 2);

        // Interviews go away with their application; people can't be deleted (only locked)
        b.Entity<Interview>().HasOne(i => i.Application).WithMany().HasForeignKey(i => i.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Interview>().HasOne(i => i.Interviewer).WithMany().HasForeignKey(i => i.InterviewerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Interview>().HasOne(i => i.CreatedBy).WithMany().HasForeignKey(i => i.CreatedById).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Interview>().HasIndex(i => i.StartAt);
        b.Entity<Interview>().HasIndex(i => new { i.InterviewerId, i.StartAt });

        b.Entity<HomeSlide>().HasData(
            new HomeSlide
            {
                Id = 1, SortOrder = 1, ImageUrl = "/img/culture/office.jpg",
                Tag = "Văn phòng", Title = "Không gian mở, ánh sáng tự nhiên", Description = "Văn phòng hiện đại tại trung tâm, thiết kế để tập trung và sáng tạo.",
                TagEn = "Offices", TitleEn = "Open space, natural light", DescriptionEn = "A modern downtown office designed for focus and creativity."
            },
            new HomeSlide
            {
                Id = 2, SortOrder = 2, ImageUrl = "/img/culture/team.jpg",
                Tag = "Đội ngũ", Title = "Cùng nhau giải bài toán khó", Description = "Những đội nhóm nhỏ, linh hoạt, được trao quyền để ra quyết định.",
                TagEn = "Team", TitleEn = "Solving hard problems together", DescriptionEn = "Small, agile teams empowered to make decisions."
            },
            new HomeSlide
            {
                Id = 3, SortOrder = 3, ImageUrl = "/img/culture/talk.jpg",
                Tag = "Học hỏi", Title = "Tech talk mỗi thứ Sáu", Description = "Chia sẻ kiến thức nội bộ, workshop và ngân sách đào tạo hằng năm.",
                TagEn = "Learning", TitleEn = "Tech talks every Friday", DescriptionEn = "Internal knowledge sharing, workshops and a yearly training budget."
            },
            new HomeSlide
            {
                Id = 4, SortOrder = 4, ImageUrl = "/img/culture/recognition.jpg",
                Tag = "Ghi nhận", Title = "Mỗi thành công đều được ghi nhận", Description = "Thưởng hiệu suất, vinh danh hằng quý và lộ trình thăng tiến rõ ràng.",
                TagEn = "Recognition", TitleEn = "Every success is recognized", DescriptionEn = "Performance bonuses, quarterly awards and a clear career path."
            },
            new HomeSlide
            {
                Id = 5, SortOrder = 5, ImageUrl = "/img/culture/trip.jpg",
                Tag = "Kết nối", Title = "Những chuyến đi đáng nhớ", Description = "Du lịch hằng năm trong và ngoài nước cùng đồng nghiệp.",
                TagEn = "Together", TitleEn = "Memorable trips", DescriptionEn = "Annual trips at home and abroad with your colleagues."
            }
        );

        b.Entity<Faq>().HasData(
            new Faq
            {
                Id = 1, SortOrder = 1,
                Question = "Làm sao để ứng tuyển?",
                Answer = "Bạn vào trang Việc làm, chọn vị trí phù hợp, điền họ tên, email và tải CV (PDF/Word, tối đa 10 MB) rồi bấm \"Nộp hồ sơ\". Chỉ mất khoảng 1 phút.",
                QuestionEn = "How do I apply?",
                AnswerEn = "Go to the Careers page, pick a role, fill in your name and email, upload your CV (PDF/Word, up to 10 MB) and click \"Submit application\". It takes about a minute.",
                Keywords = "ứng tuyển, nộp hồ sơ, nộp cv, gửi cv, cách nộp, apply, application, submit, send cv"
            },
            new Faq
            {
                Id = 2, SortOrder = 2,
                Question = "Bao lâu thì tôi nhận được phản hồi?",
                Answer = "Bộ phận tuyển dụng sẽ phản hồi trong vòng 3–5 ngày làm việc kể từ khi bạn nộp hồ sơ, qua email hoặc điện thoại.",
                QuestionEn = "When will I hear back?",
                AnswerEn = "Our recruiters reply within 3–5 working days after you apply, by email or phone.",
                Keywords = "phản hồi, bao lâu, khi nào, kết quả, liên hệ lại, chờ, hear back, how long, response, reply, result, when"
            },
            new Faq
            {
                Id = 3, SortOrder = 3,
                Question = "Quy trình tuyển dụng gồm những bước nào?",
                Answer = "Gồm 4 bước: (1) Nộp hồ sơ online, (2) Sàng lọc & liên hệ, (3) Phỏng vấn với quản lý trực tiếp — online hoặc tại văn phòng, (4) Nhận offer & onboarding.",
                QuestionEn = "What is the hiring process?",
                AnswerEn = "Four steps: (1) apply online, (2) screening & contact, (3) interview with your future manager — online or at the office, (4) offer & onboarding.",
                Keywords = "quy trình, các bước, phỏng vấn, vòng, process, steps, interview, stages"
            },
            new Faq
            {
                Id = 4, SortOrder = 4,
                Question = "Công ty có những phúc lợi gì?",
                Answer = "Lương thưởng cạnh tranh, review 2 lần/năm, thưởng hiệu suất, bảo hiểm sức khỏe cao cấp, khám sức khỏe định kỳ, nghỉ phép linh hoạt, team building và du lịch hằng năm.",
                QuestionEn = "What benefits do you offer?",
                AnswerEn = "Competitive pay with reviews twice a year, performance bonuses, premium health insurance, regular check-ups, flexible leave, team building and annual company trips.",
                Keywords = "phúc lợi, chế độ, đãi ngộ, bảo hiểm, thưởng, nghỉ phép, du lịch, benefits, perks, insurance, bonus, leave, vacation"
            },
            new Faq
            {
                Id = 5, SortOrder = 5,
                Question = "Có được làm việc hybrid hoặc từ xa không?",
                Answer = "Có. Công ty áp dụng làm việc hybrid linh hoạt; số ngày làm tại văn phòng tùy theo vị trí và thỏa thuận với quản lý.",
                QuestionEn = "Can I work hybrid or remotely?",
                AnswerEn = "Yes. We work flexibly in a hybrid model; office days depend on the role and your manager.",
                Keywords = "hybrid, từ xa, remote, làm ở nhà, wfh, work from home, linh hoạt, flexible"
            },
            new Faq
            {
                Id = 6, SortOrder = 6,
                Question = "Văn phòng công ty ở đâu?",
                Answer = "NNG có văn phòng tại TP. Hồ Chí Minh, Hà Nội và Đà Nẵng. Địa điểm làm việc cụ thể được ghi trên từng tin tuyển dụng.",
                QuestionEn = "Where are your offices?",
                AnswerEn = "NNG has offices in Ho Chi Minh City, Hanoi and Da Nang. Each job post shows its work location.",
                Keywords = "văn phòng, địa chỉ, ở đâu, chi nhánh, office, offices, address, where, location"
            },
            new Faq
            {
                Id = 7, SortOrder = 7,
                Question = "Mức lương như thế nào?",
                Answer = "Mức lương được ghi trên từng tin tuyển dụng và có thể thương lượng theo năng lực, kinh nghiệm. Lương được review 2 lần mỗi năm.",
                QuestionEn = "What is the salary?",
                AnswerEn = "Each job post shows its salary range, negotiable based on skills and experience. Salaries are reviewed twice a year.",
                Keywords = "lương, thu nhập, mức lương, bao nhiêu tiền, salary, pay, wage, compensation, income"
            },
            new Faq
            {
                Id = 8, SortOrder = 8,
                Question = "Công ty có tuyển thực tập sinh hoặc fresher không?",
                Answer = "Có, chúng tôi tuyển thực tập sinh và fresher theo từng đợt. Bạn hãy theo dõi trang Việc làm và Tin tức để không bỏ lỡ.",
                QuestionEn = "Do you hire interns or fresh graduates?",
                AnswerEn = "Yes, we hire interns and fresh graduates in batches. Keep an eye on the Careers and News pages.",
                Keywords = "thực tập, thực tập sinh, fresher, sinh viên, mới ra trường, chưa có kinh nghiệm, intern, internship, graduate, student, no experience"
            },
            new Faq
            {
                Id = 9, SortOrder = 9,
                Question = "Làm sao liên hệ bộ phận tuyển dụng?",
                Answer = "Bạn có thể gửi email tới tuyendung@congty.vn hoặc gọi 028 9999 9999 (giờ hành chính).",
                QuestionEn = "How can I contact the recruitment team?",
                AnswerEn = "Email tuyendung@congty.vn or call 028 9999 9999 during office hours.",
                Keywords = "liên hệ, email, số điện thoại, điện thoại, hotline, gọi, contact, phone, call, hr, recruiter"
            },
            new Faq
            {
                Id = 10, SortOrder = 10,
                Question = "Tôi muốn sửa hoặc nộp lại hồ sơ thì làm sao?",
                Answer = "Bạn chỉ cần nộp lại hồ sơ mới cho vị trí đó; bộ phận tuyển dụng sẽ xem hồ sơ gần nhất của bạn.",
                QuestionEn = "How do I update or resubmit my application?",
                AnswerEn = "Just submit a new application for the same role; our recruiters will review your latest one.",
                Keywords = "sửa hồ sơ, nộp lại, cập nhật cv, đổi cv, thay cv, update, resubmit, change cv, edit application"
            }
        );

        b.Entity<News>().HasData(
            new News
            {
                Id = 1,
                Title = "Công ty mở rộng văn phòng mới tại Q.1",
                Summary = "Chúng tôi vừa khai trương văn phòng thứ 2",
                Content = "Nội dung chi tiết về văn phòng mới...",
                ThumbnailUrl = "/img/news1.jpg",
                TitleEn = "We are opening a new office in District 1",
                SummaryEn = "We have just opened our second office",
                ContentEn = "Details about the new office...",
                PublishedAt = SeedTime.AddTicks(2590)
            }
        );
    }
}