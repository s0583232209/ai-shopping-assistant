// הלקוח של Cohere (D-08, D-113): POST /v2/embed. כל תקלה (אין מפתח, רשת, timeout, תשובה לא תקינה) הופכת ל-EmbeddingUnavailableException, והחיפוש ממשיך בלי דירוג (D-115). המפתח לא נרשם בלוג אף פעם
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shop.Infrastructure.Options;
using Shop.Services.Exceptions;
using Shop.Services.Interfaces;

namespace Shop.Infrastructure.Clients;

public class CohereEmbeddingService : IEmbeddingService
{
    // The column is vector(1024) (D-86). Any other length would fail when saving or ranking
    public const int Dimension = 1024;

    // Cohere accepts at most 96 texts in one call. The catalog has 30
    public const int MaxTextsPerCall = 96;

    // Cohere's JSON is snake_case: input_type, embedding_types, output_dimension, billed_units
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private readonly HttpClient _httpClient;
    private readonly CohereOptions _options;
    private readonly ILogger<CohereEmbeddingService> _logger;

    // HttpClient comes from AddHttpClient, already with BaseAddress
    public CohereEmbeddingService(HttpClient httpClient, IOptions<CohereOptions> options,
                                  ILogger<CohereEmbeddingService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<List<float[]>> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken ct)
    {
        if (texts.Count == 0)
        {
            return new List<float[]>();
        }

        if (texts.Count > MaxTextsPerCall)
        {
            throw new ArgumentException(
                $"Cohere accepts at most {MaxTextsPerCall} texts per call, got {texts.Count}.", nameof(texts));
        }

        return await EmbedAsync(texts, "search_document", _options.DocumentsTimeoutSeconds, ct);
    }

    public async Task<float[]> EmbedQueryAsync(string text, CancellationToken ct)
    {
        List<float[]> vectors = await EmbedAsync(new[] { text }, "search_query", _options.QueryTimeoutSeconds, ct);
        return vectors[0];
    }

    private async Task<List<float[]>> EmbedAsync(IReadOnlyList<string> texts, string inputType,
                                                 int timeoutSeconds, CancellationToken ct)
    {
        // No key = no call. The server still runs, only text ranking is unavailable (D-115)
        if (string.IsNullOrEmpty(_options.ApiKey))
        {
            _logger.LogWarning("Cohere API key is not configured, embeddings are unavailable");
            throw new EmbeddingUnavailableException("Cohere API key is not configured");
        }

        var body = new CohereEmbedRequest(
                            Model: _options.Model,
                            Texts: texts,
                            InputType: inputType,                 // "search_document" or "search_query" (D-113)
                            EmbeddingTypes: new[] { "float" },    // plain decimal numbers, like float[] in Domain
                            OutputDimension: Dimension);          // 1024, like the column (D-86)

        using var request = new HttpRequestMessage(HttpMethod.Post, "/v2/embed");
        request.Content = JsonContent.Create(body, options: JsonOptions);
        // The key is only in this header, and headers are never logged
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

        // A timeout per call: a query must be fast (search_products), seed data may take longer (D-118)
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        _logger.LogInformation("Calling Cohere embed: model {Model}, input_type {InputType}, {Count} texts",
            _options.Model, inputType, texts.Count);
        var stopwatch = Stopwatch.StartNew();

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, timeout.Token);
        }
        catch (HttpRequestException ex)
        {
            // Network error: no connection, unknown host, certificate problem
            _logger.LogError(ex, "Cohere network error after {DurationMs} ms", stopwatch.ElapsedMilliseconds);
            throw new EmbeddingUnavailableException("Cohere network error", ex);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            // Our timeout passed. (If ct itself was cancelled, the caller left: not our error)
            _logger.LogError(ex, "Cohere timeout after {TimeoutSeconds} s", timeoutSeconds);
            throw new EmbeddingUnavailableException("Cohere timeout", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                // Cohere's error body explains the problem (e.g. invalid key) and does not contain the key
                string errorBody = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("Cohere answered {Status} in {DurationMs} ms with body {Body}",
                    (int)response.StatusCode, stopwatch.ElapsedMilliseconds, errorBody);
                throw new EmbeddingUnavailableException($"Cohere returned {(int)response.StatusCode}");
            }

            CohereEmbedResponse? result;
            try
            {
                result = await response.Content.ReadFromJsonAsync<CohereEmbedResponse>(JsonOptions, ct);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Cohere returned a body that is not valid JSON");
                throw new EmbeddingUnavailableException("Cohere returned invalid JSON", ex);
            }

            // One vector per text, each of exactly 1024 numbers. Anything else would break the database
            List<float[]>? vectors = result?.Embeddings?.Float;
            if (vectors == null || vectors.Count != texts.Count || vectors.Any(v => v.Length != Dimension))
            {
                _logger.LogError("Cohere returned an unexpected body: expected {Expected} vectors of {Dimension}",
                    texts.Count, Dimension);
                throw new EmbeddingUnavailableException("Cohere returned an unexpected body");
            }

            _logger.LogInformation("Cohere answered {Status} in {DurationMs} ms: {Count} vectors, {InputTokens} input tokens",
                (int)response.StatusCode, stopwatch.ElapsedMilliseconds, vectors.Count,
                result!.Meta?.BilledUnits?.InputTokens);
            return vectors;
        }
    }

    // Cohere's request and response (only the fields we use). Names become snake_case through JsonOptions
    private record CohereEmbedRequest(string Model, IReadOnlyList<string> Texts, string InputType,
                                      string[] EmbeddingTypes, int OutputDimension);
    private record CohereEmbedResponse(CohereEmbeddings? Embeddings, CohereMeta? Meta);
    private record CohereEmbeddings(List<float[]>? Float);
    private record CohereMeta(CohereBilledUnits? BilledUnits);
    private record CohereBilledUnits(int? InputTokens);
}