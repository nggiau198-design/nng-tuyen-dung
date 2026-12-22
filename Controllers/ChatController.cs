using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebApplication1.Services;

namespace WebApplication1.Controllers;

public record ChatRequest(string? Message, List<ChatTurn>? History);

// Public Q&A endpoint for the chat widget. No login or cookies are changed, so no antiforgery token;
// rate-limited per IP (each AI answer costs money).
public class ChatController : Controller
{
    private const int MaxMessageLength = 500;
    private const int MaxBodyBytes = 32 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly ChatbotService _bot;

    public ChatController(ChatbotService bot) => _bot = bot;

    [HttpPost]
    [IgnoreAntiforgeryToken]
    [EnableRateLimiting("chat")]
    [RequestSizeLimit(MaxBodyBytes)]
    public async Task<IActionResult> Ask(CancellationToken ct)
    {
        // Read the body here (not via [FromBody]) so an oversized or malformed body is a 413/400, not a 500
        ChatRequest? request;
        try
        {
            request = await JsonSerializer.DeserializeAsync<ChatRequest>(Request.Body, Json, ct);
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge);
        }
        catch (JsonException)
        {
            return BadRequest();
        }

        var message = request?.Message?.Trim();
        if (string.IsNullOrEmpty(message)) return BadRequest();
        if (message.Length > MaxMessageLength) message = message[..MaxMessageLength];

        var reply = await _bot.AskAsync(message, request!.History ?? new List<ChatTurn>(), ct);
        return Json(reply);
    }
}
