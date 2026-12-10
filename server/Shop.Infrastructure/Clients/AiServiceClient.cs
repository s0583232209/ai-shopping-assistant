// הלקוח של ai-service (SPEC §4.6): שולח POST /chat עם X-Internal-Key ו-X-Request-Id.
// כל תקלה (רשת, timeout, תשובה שאינה הצלחה) הופכת ל-AiServiceUnavailableException, כלומר 503 (D-34).
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shop.Infrastructure.Options;
using Shop.Services.DTOs;
using Shop.Services.Exceptions;
using Shop.Services.Interfaces;

namespace Shop.Infrastructure.Clients;

public class AiServiceClient : IAiServiceClient
{
    // camelCase names, like the JSON of ai-service (API.md)
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly AiServiceOptions _options;
    private readonly ILogger<AiServiceClient> _logger;

    // HttpClient comes from AddHttpClient, already with BaseAddress and Timeout
    public AiServiceClient(HttpClient httpClient, IOptions<AiServiceOptions> options,
                           ILogger<AiServiceClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;   // .Value = the filled settings object
        _logger = logger;
    }

    public async Task<AiChatResultDto> ChatAsync(List<HistoryMessageDto> history, string message,
                                                 string requestId, CancellationToken ct)
    {
        var body = new { history, message };

        using var request = new HttpRequestMessage(HttpMethod.Post, "/chat");
        request.Content = JsonContent.Create(body, options: JsonOptions);
        request.Headers.Add("X-Internal-Key", _options.InternalApiKey);
        request.Headers.Add("X-Request-Id", requestId);

        // The body is logged in full (D-47). Headers are not logged, so the key never is
        _logger.LogInformation("Calling ai-service POST /chat with body {Body}",
            JsonSerializer.Serialize(body, JsonOptions));
        var stopwatch = Stopwatch.StartNew();

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            // Network error: service down, connection refused, unknown host
            _logger.LogError(ex, "ai-service network error after {DurationMs} ms", stopwatch.ElapsedMilliseconds);
            throw new AiServiceUnavailableException("ai-service network error", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            // HttpClient.Timeout passed. (If ct itself was cancelled, the caller left: not our error)
            _logger.LogError(ex, "ai-service timeout after {TimeoutSeconds} s", _options.TimeoutSeconds);
            throw new AiServiceUnavailableException("ai-service timeout", ex);
        }

        using (response)
        {
            string responseBody = await response.Content.ReadAsStringAsync(ct);
            _logger.LogInformation("ai-service answered {Status} in {DurationMs} ms with body {Body}",
                (int)response.StatusCode, stopwatch.ElapsedMilliseconds, responseBody);

            // 5xx is the documented case (D-34). 401/422 mean a bug on our side, and the customer
            // cannot fix it either, so they get the same 503. The real status is in the log above
            if (!response.IsSuccessStatusCode)
            {
                throw new AiServiceUnavailableException($"ai-service returned {(int)response.StatusCode}");
            }

            AiChatResultDto? result = JsonSerializer.Deserialize<AiChatResultDto>(responseBody, JsonOptions);
            if (result == null)
            {
                throw new AiServiceUnavailableException("ai-service returned an empty body");
            }
            return result;
        }
    }
}