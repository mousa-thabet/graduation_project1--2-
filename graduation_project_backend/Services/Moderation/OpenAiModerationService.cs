using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using graduation_project_backend.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace graduation_project_backend.Services.Moderation;

public sealed class OpenAiModerationService : IContentModerationService
{
    private readonly HttpClient _httpClient;
    private readonly OpenAiModerationOptions _options;
    private readonly ILogger<OpenAiModerationService> _logger;

    public OpenAiModerationService(
        HttpClient httpClient,
        IOptions<OpenAiModerationOptions> options,
        ILogger<OpenAiModerationService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ContentModerationResult> ModerateAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new ContentModerationResult(ModerationDecision.Allowed);
        }

        // Complementary local Arabic/English profanity check before calling OpenAI.
        if (LocalProfanityFilter.ContainsAbusiveContent(text))
        {
            _logger.LogInformation("Comment rejected by local profanity filter.");
            return new ContentModerationResult(ModerationDecision.Flagged, "local_filter");
        }

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            _logger.LogError("OpenAI moderation API key is not configured.");
            return new ContentModerationResult(ModerationDecision.Unavailable, "missing_api_key");
        }

        var endpoint = string.IsNullOrWhiteSpace(_options.ModerationEndpoint)
            ? "https://api.openai.com/v1/moderations"
            : _options.ModerationEndpoint.Trim();

        var model = string.IsNullOrWhiteSpace(_options.Model)
            ? "omni-moderation-latest"
            : _options.Model.Trim();

        var timeoutSeconds = _options.TimeoutSeconds > 0 ? _options.TimeoutSeconds : 10;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey.Trim());
            request.Content = JsonContent.Create(new ModerationRequest
            {
                Model = model,
                Input = text
            });

            using var response = await _httpClient.SendAsync(request, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "OpenAI moderation request failed with HTTP status {StatusCode}.",
                    (int)response.StatusCode);
                return new ContentModerationResult(ModerationDecision.Unavailable, "upstream_http_error");
            }

            var payload = await response.Content.ReadFromJsonAsync<ModerationResponse>(
                cancellationToken: timeoutCts.Token);

            if (payload?.Results is null || payload.Results.Count == 0)
            {
                _logger.LogWarning("OpenAI moderation response did not contain any results.");
                return new ContentModerationResult(ModerationDecision.Unavailable, "empty_response");
            }

            if (payload.Results[0].Flagged)
            {
                _logger.LogInformation("Comment flagged by OpenAI moderation API.");
                return new ContentModerationResult(ModerationDecision.Flagged, "openai_flagged");
            }

            return new ContentModerationResult(ModerationDecision.Allowed);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("OpenAI moderation request timed out.");
            return new ContentModerationResult(ModerationDecision.Unavailable, "timeout");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("OpenAI moderation request failed due to a network error ({ExceptionType}).", ex.GetType().Name);
            return new ContentModerationResult(ModerationDecision.Unavailable, "network_error");
        }
        catch (JsonException ex)
        {
            _logger.LogWarning("OpenAI moderation response could not be parsed ({ExceptionType}).", ex.GetType().Name);
            return new ContentModerationResult(ModerationDecision.Unavailable, "invalid_response");
        }
    }

    private sealed class ModerationRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; init; } = string.Empty;

        [JsonPropertyName("input")]
        public string Input { get; init; } = string.Empty;
    }

    private sealed class ModerationResponse
    {
        [JsonPropertyName("results")]
        public List<ModerationItem>? Results { get; init; }
    }

    private sealed class ModerationItem
    {
        [JsonPropertyName("flagged")]
        public bool Flagged { get; init; }
    }
}
