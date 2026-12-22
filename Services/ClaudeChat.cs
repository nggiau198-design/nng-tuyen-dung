using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;

namespace WebApplication1.Services;

// Optional AI answers via the Claude API. Enabled only when an API key is configured
// (Anthropic:ApiKey in configuration / user-secrets, or the ANTHROPIC_API_KEY environment variable).
public sealed class ClaudeChat
{
    private readonly AnthropicClient? _client;
    private readonly ILogger<ClaudeChat> _log;

    public ClaudeChat(IConfiguration cfg, ILogger<ClaudeChat> log)
    {
        _log = log;
        Model = cfg["Chatbot:Model"] is { Length: > 0 } m ? m : "claude-opus-5-5";
        var key = cfg["Anthropic:ApiKey"];
        if (string.IsNullOrWhiteSpace(key)) key = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
        if (!string.IsNullOrWhiteSpace(key) && cfg.GetValue("Chatbot:UseAI", true))
            _client = new AnthropicClient { ApiKey = key };
    }

    public bool Enabled => _client != null;
    public string Model { get; }

    /// <summary>Returns Claude's answer, or null when AI is off, the request failed, or it was declined.</summary>
    public async Task<string?> AskAsync(string instructions, string knowledge, IReadOnlyList<ChatTurn> history, string message, CancellationToken ct)
    {
        if (_client == null) return null;

        var messages = new List<BetaMessageParam>();
        foreach (var turn in history)
        {
            if (turn.Role == "user") messages.Add(new BetaUserMessageParam { Content = turn.Text });
            else messages.Add(new BetaAssistantMessageParam { Content = turn.Text });
        }
        messages.Add(new BetaUserMessageParam { Content = message });

        try
        {
            var response = await _client.Beta.Messages.Create(new MessageCreateParams
            {
                Model = Model,
                MaxTokens = 4096,
                // Short chat answers: low effort keeps replies quick and cheap
                OutputConfig = new BetaOutputConfig { Effort = Effort.Low },
                // If a request is declined by a safety classifier, let the API retry it on a suitable model
                Betas = [Anthropic.Models.Beta.AnthropicBeta.ServerSideFallback2026_07_01],
                Fallbacks = new Default(),
                System = new List<BetaTextBlockParam>
                {
                    new() { Text = instructions },
                    // Instructions + knowledge form a stable prefix: cache it across visitors
                    new() { Text = knowledge, CacheControl = new BetaCacheControlEphemeral() },
                },
                Messages = messages,
            }, ct);

            if (response.StopReason == "refusal") return null;

            var text = string.Join("\n", response.Content
                .Select(b => b.Value)
                .OfType<BetaTextBlock>()
                .Select(t => t.Text)).Trim();
            return text.Length > 0 ? text : null;
        }
        catch (AnthropicRateLimitException ex)
        {
            _log.LogWarning(ex, "Claude rate limited; answering from FAQ instead");
        }
        catch (Anthropic5xxException ex)
        {
            _log.LogWarning(ex, "Claude unavailable; answering from FAQ instead");
        }
        catch (AnthropicUnauthorizedException ex)
        {
            _log.LogError(ex, "Claude API key rejected; check Anthropic:ApiKey / ANTHROPIC_API_KEY");
        }
        catch (AnthropicApiException ex)
        {
            _log.LogError(ex, "Claude request failed; answering from FAQ instead");
        }
        catch (AnthropicIOException ex)
        {
            _log.LogWarning(ex, "Could not reach the Claude API; answering from FAQ instead");
        }
        return null;
    }
}
