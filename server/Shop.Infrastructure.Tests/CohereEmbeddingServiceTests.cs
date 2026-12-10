// בדיקות ל-CohereEmbeddingService, בלי שום קריאה אמיתית ל-Cohere (פריט 5 בצ'קליסט של 2.1):
// - כל בקשה נעצרת ב-FakeHttpMessageHandler ולא יוצאת לרשת.
// - הכתובת היא https://cohere.invalid. הסיומת .invalid שמורה בתקן ולא קיימת, כך שגם בטעות אין לאן לשלוח.
// - המפתח מזויף.
// בלי Trait של Integration: לא צריך מסד, ולכן הבדיקות רצות בהרצה הרגילה.
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Shop.Infrastructure.Clients;
using Shop.Infrastructure.Options;
using Shop.Infrastructure.Tests.Fakes;
using Shop.Services.Exceptions;

namespace Shop.Infrastructure.Tests;

public class CohereEmbeddingServiceTests
{
    private const string FakeKey = "test-key-not-real";

    private static (CohereEmbeddingService Service, FakeHttpMessageHandler Handler, ListLogger<CohereEmbeddingService> Logger)
        Create(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond,
               string apiKey = FakeKey, int queryTimeoutSeconds = 3)
    {
        var handler = new FakeHttpMessageHandler(respond);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://cohere.invalid") };
        var options = Microsoft.Extensions.Options.Options.Create(new CohereOptions
        {
            BaseUrl = "https://cohere.invalid",
            Model = "embed-v4.0",
            ApiKey = apiKey,
            QueryTimeoutSeconds = queryTimeoutSeconds,
            DocumentsTimeoutSeconds = 30
        });
        var logger = new ListLogger<CohereEmbeddingService>();
        return (new CohereEmbeddingService(httpClient, options, logger), handler, logger);
    }

    // תשובה בפורמט של Cohere: וקטור אחד לכל טקסט. הערך הראשון בכל וקטור הוא מספר הטקסט, כדי לבדוק את הסדר
    private static Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Answer(
        int vectorCount, int dimension = CohereEmbeddingService.Dimension)
    {
        return (_, _) =>
        {
            var vectors = Enumerable.Range(0, vectorCount)
                .Select(i => Enumerable.Range(0, dimension).Select(j => j == 0 ? (float)i : 0.5f).ToArray())
                .ToList();
            var body = new
            {
                id = "test",
                embeddings = new { @float = vectors },
                meta = new { billed_units = new { input_tokens = 7 } }
            };
            return Task.FromResult(Json(HttpStatusCode.OK, JsonSerializer.Serialize(body)));
        };
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body)
    {
        return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }

    // ---------- הבקשה ----------

    [Fact]
    public async Task Query_SendsPostToV2Embed_WithBearerKey_AndSearchQueryBody()
    {
        var (service, handler, _) = Create(Answer(1));

        await service.EmbedQueryAsync("לחתונה", CancellationToken.None);

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://cohere.invalid/v2/embed", request.RequestUri!.ToString());
        Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        Assert.Equal(FakeKey, request.Headers.Authorization.Parameter);

        // הגוף ב-snake_case, כמו שה-API של Cohere מצפה (D-113)
        using JsonDocument body = JsonDocument.Parse(handler.RequestBodies[0]);
        JsonElement root = body.RootElement;
        Assert.Equal("embed-v4.0", root.GetProperty("model").GetString());
        Assert.Equal("search_query", root.GetProperty("input_type").GetString());
        Assert.Equal("float", root.GetProperty("embedding_types")[0].GetString());
        Assert.Equal(1024, root.GetProperty("output_dimension").GetInt32());
        Assert.Equal("לחתונה", root.GetProperty("texts")[0].GetString());
    }

    [Fact]
    public async Task Documents_SendsAllTextsInOneCall_WithSearchDocument()
    {
        var (service, handler, _) = Create(Answer(3));

        await service.EmbedDocumentsAsync(new[] { "א", "ב", "ג" }, CancellationToken.None);

        Assert.Single(handler.Requests);
        using JsonDocument body = JsonDocument.Parse(handler.RequestBodies[0]);
        Assert.Equal("search_document", body.RootElement.GetProperty("input_type").GetString());
        Assert.Equal(3, body.RootElement.GetProperty("texts").GetArrayLength());
    }

    // ---------- התשובה ----------

    [Fact]
    public async Task Query_ReturnsTheVector()
    {
        var (service, _, _) = Create(Answer(1));

        float[] vector = await service.EmbedQueryAsync("לחתונה", CancellationToken.None);

        Assert.Equal(CohereEmbeddingService.Dimension, vector.Length);
        Assert.Equal(0.5f, vector[1]);
    }

    [Fact]
    public async Task Documents_ReturnsOneVectorPerText_InOrder()
    {
        var (service, _, _) = Create(Answer(3));

        List<float[]> vectors = await service.EmbedDocumentsAsync(new[] { "א", "ב", "ג" }, CancellationToken.None);

        Assert.Equal(3, vectors.Count);
        Assert.Equal(new[] { 0f, 1f, 2f }, vectors.Select(v => v[0]));
    }

    [Fact]
    public async Task Documents_EmptyList_NoCall()
    {
        var (service, handler, _) = Create(Answer(0));

        List<float[]> vectors = await service.EmbedDocumentsAsync(Array.Empty<string>(), CancellationToken.None);

        Assert.Empty(vectors);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Documents_MoreThanMax_ThrowsArgumentException_NoCall()
    {
        // באג שלנו ולא תקלה של Cohere, ולכן לא EmbeddingUnavailableException
        var (service, handler, _) = Create(Answer(97));
        string[] texts = Enumerable.Repeat("x", CohereEmbeddingService.MaxTextsPerCall + 1).ToArray();

        await Assert.ThrowsAsync<ArgumentException>(() => service.EmbedDocumentsAsync(texts, CancellationToken.None));

        Assert.Empty(handler.Requests);
    }

    // ---------- כשלים: כולם EmbeddingUnavailableException (D-115) ----------

    [Fact]
    public async Task NoApiKey_ThrowsUnavailable_AndSendsNothing()
    {
        var (service, handler, _) = Create(Answer(1), apiKey: "");

        await Assert.ThrowsAsync<EmbeddingUnavailableException>(
            () => service.EmbedQueryAsync("לחתונה", CancellationToken.None));

        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ErrorStatus_ThrowsUnavailable(HttpStatusCode status)
    {
        var (service, _, _) = Create((_, _) => Task.FromResult(Json(status, """{"message":"error"}""")));

        await Assert.ThrowsAsync<EmbeddingUnavailableException>(
            () => service.EmbedQueryAsync("לחתונה", CancellationToken.None));
    }

    [Fact]
    public async Task NetworkError_ThrowsUnavailable()
    {
        var (service, _, _) = Create((_, _) => throw new HttpRequestException("no connection"));

        var ex = await Assert.ThrowsAsync<EmbeddingUnavailableException>(
            () => service.EmbedQueryAsync("לחתונה", CancellationToken.None));

        Assert.IsType<HttpRequestException>(ex.InnerException);
    }

    [Fact]
    public async Task Timeout_ThrowsUnavailable()
    {
        // ה-handler מחכה עד שהבקשה מבוטלת. timeout של שנייה אחת, כדי שהבדיקה תהיה קצרה
        var (service, _, _) = Create(async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return Json(HttpStatusCode.OK, "{}");
        }, queryTimeoutSeconds: 1);

        await Assert.ThrowsAsync<EmbeddingUnavailableException>(
            () => service.EmbedQueryAsync("לחתונה", CancellationToken.None));
    }

    [Fact]
    public async Task CallerCancelled_IsNotUnavailable()
    {
        // הלקוח עזב: זו לא תקלה של Cohere, והחריגה ממשיכה כמו שהיא
        var (service, _, _) = Create(async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return Json(HttpStatusCode.OK, "{}");
        });
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.EmbedQueryAsync("לחתונה", cancelled.Token));

        Assert.IsNotType<EmbeddingUnavailableException>(ex);
    }

    [Fact]
    public async Task WrongDimension_ThrowsUnavailable()
    {
        // וקטור באורך אחר היה נכשל רק בשמירה למסד או בדירוג (D-86)
        var (service, _, _) = Create(Answer(1, dimension: 512));

        await Assert.ThrowsAsync<EmbeddingUnavailableException>(
            () => service.EmbedQueryAsync("לחתונה", CancellationToken.None));
    }

    [Fact]
    public async Task WrongVectorCount_ThrowsUnavailable()
    {
        var (service, _, _) = Create(Answer(2));

        await Assert.ThrowsAsync<EmbeddingUnavailableException>(
            () => service.EmbedDocumentsAsync(new[] { "א", "ב", "ג" }, CancellationToken.None));
    }

    [Fact]
    public async Task InvalidJson_ThrowsUnavailable()
    {
        var (service, _, _) = Create((_, _) => Task.FromResult(Json(HttpStatusCode.OK, "not json")));

        await Assert.ThrowsAsync<EmbeddingUnavailableException>(
            () => service.EmbedQueryAsync("לחתונה", CancellationToken.None));
    }

    [Fact]
    public async Task MissingEmbeddings_ThrowsUnavailable()
    {
        var (service, _, _) = Create((_, _) => Task.FromResult(Json(HttpStatusCode.OK, """{"id":"x"}""")));

        await Assert.ThrowsAsync<EmbeddingUnavailableException>(
            () => service.EmbedQueryAsync("לחתונה", CancellationToken.None));
    }

    // ---------- לוג ----------

    [Fact]
    public async Task Success_LogsModelCountAndTokens_ButNeverTheKey()
    {
        var (service, _, logger) = Create(Answer(1));

        await service.EmbedQueryAsync("לחתונה", CancellationToken.None);

        Assert.Contains(logger.Lines, line => line.Contains("embed-v4.0") && line.Contains("search_query"));
        Assert.Contains(logger.Lines, line => line.Contains("7 input tokens"));
        Assert.DoesNotContain(logger.Lines, line => line.Contains(FakeKey));
    }

    [Fact]
    public async Task Failure_LogsStatusAndBody_ButNeverTheKey()
    {
        var (service, _, logger) = Create((_, _) =>
            Task.FromResult(Json(HttpStatusCode.Unauthorized, """{"message":"invalid api token"}""")));

        await Assert.ThrowsAsync<EmbeddingUnavailableException>(
            () => service.EmbedQueryAsync("לחתונה", CancellationToken.None));

        Assert.Contains(logger.Lines, line => line.Contains("401") && line.Contains("invalid api token"));
        Assert.DoesNotContain(logger.Lines, line => line.Contains(FakeKey));
    }
}
