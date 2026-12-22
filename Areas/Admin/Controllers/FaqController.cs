using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Areas.Admin.Controllers;

// Questions & answers used by the chat widget
public class FaqController : AdminControllerBase
{
    private const string EditableFields = "Question,Answer,QuestionEn,AnswerEn,Keywords,SortOrder,IsActive";
    private readonly AppDbContext _db;
    public FaqController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? q, [FromServices] ClaudeChat claude)
    {
        var faqs = _db.Faqs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            faqs = faqs.Where(f => f.Question.Contains(q) || f.Answer.Contains(q) || f.Keywords.Contains(q) || (f.QuestionEn != null && f.QuestionEn.Contains(q)));
        ViewBag.Query = q;
        ViewBag.AiEnabled = claude.Enabled;
        ViewBag.AiModel = claude.Model;
        // Questions visitors asked that the chat couldn't answer, most frequent first
        ViewBag.Unanswered = await _db.ChatQuestions.AsNoTracking()
            .Where(c => !c.IsResolved)
            .OrderByDescending(c => c.Count).ThenByDescending(c => c.LastAskedAt)
            .Take(50)
            .ToListAsync();
        return View(await faqs.OrderBy(f => f.SortOrder).ThenBy(f => f.Id).ToListAsync());
    }

    public async Task<IActionResult> Create(int? fromQuestion)
    {
        var next = (await _db.Faqs.MaxAsync(f => (int?)f.SortOrder) ?? 0) + 1;
        var faq = new Faq { SortOrder = next, IsActive = true };

        // Start from a visitor's unanswered question
        if (fromQuestion != null && await _db.ChatQuestions.FindAsync(fromQuestion) is { } q)
        {
            if (q.Lang == "en") faq.QuestionEn = q.Text; else faq.Question = q.Text;
            faq.Keywords = q.Text;
            ViewBag.FromQuestion = q.Id;
        }
        return View("Form", faq);
    }

    [HttpPost]
    public async Task<IActionResult> Create([Bind(EditableFields)] Faq input, int? fromQuestion)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.FromQuestion = fromQuestion;
            return View("Form", input);
        }
        input.Keywords ??= "";
        _db.Faqs.Add(input);
        if (fromQuestion != null && await _db.ChatQuestions.FindAsync(fromQuestion) is { } q) q.IsResolved = true;
        await _db.SaveChangesAsync();
        Flash("Đã thêm câu hỏi.");
        return RedirectToAction(nameof(Index));
    }

    // "Bỏ qua": hide an unanswered question without creating an FAQ
    [HttpPost]
    public async Task<IActionResult> DismissQuestion(int id)
    {
        if (await _db.ChatQuestions.FindAsync(id) is { } q)
        {
            q.IsResolved = true;
            await _db.SaveChangesAsync();
            Flash("Đã bỏ qua câu hỏi.");
        }
        return RedirectToAction(nameof(Index), null, "unanswered");
    }

    public async Task<IActionResult> Edit(int id)
    {
        var faq = await _db.Faqs.FindAsync(id);
        return faq == null ? NotFound() : View("Form", faq);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind(EditableFields)] Faq input)
    {
        var faq = await _db.Faqs.FindAsync(id);
        if (faq == null) return NotFound();
        if (!ModelState.IsValid)
        {
            input.Id = id;
            return View("Form", input);
        }
        faq.Question = input.Question;
        faq.Answer = input.Answer;
        faq.QuestionEn = input.QuestionEn;
        faq.AnswerEn = input.AnswerEn;
        faq.Keywords = input.Keywords ?? "";
        faq.SortOrder = input.SortOrder;
        faq.IsActive = input.IsActive;
        await _db.SaveChangesAsync();
        Flash("Đã lưu câu hỏi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var faq = await _db.Faqs.FindAsync(id);
        if (faq == null) return NotFound();
        faq.IsActive = !faq.IsActive;
        await _db.SaveChangesAsync();
        Flash(faq.IsActive ? "Đã bật câu hỏi." : "Đã tắt câu hỏi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var faq = await _db.Faqs.FindAsync(id);
        if (faq == null) return NotFound();
        _db.Faqs.Remove(faq);
        await _db.SaveChangesAsync();
        Flash("Đã xóa câu hỏi.");
        return RedirectToAction(nameof(Index));
    }
}
