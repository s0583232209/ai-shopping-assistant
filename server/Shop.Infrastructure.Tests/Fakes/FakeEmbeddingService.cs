// שירות embeddings מזויף לבדיקות של Infrastructure: Cohere לא נקרא באמת (פריט 5 בצ'קליסט של 2.1).
// מחזיר וקטור באורך 1024, כי הוא נשמר בעמודה vector(1024) (D-86). יכול לזרוק חריגה, כדי לבדוק את D-115.
using Shop.Infrastructure.Clients;
using Shop.Services.Interfaces;

namespace Shop.Infrastructure.Tests.Fakes;

public class FakeEmbeddingService : IEmbeddingService
{
    // כל הקריאות ל-EmbedDocumentsAsync. כל קריאה היא רשימת הטקסטים שנשלחו בה
    public List<IReadOnlyList<string>> DocumentCalls { get; } = new();

    // אם נקבע, כל קריאה זורקת את החריגה הזו
    public Exception? ThrowOnCall { get; set; }

    public static float[] CreateVector(float first = 1f)
    {
        var vector = new float[CohereEmbeddingService.Dimension];
        vector[0] = first;
        return vector;
    }

    public Task<List<float[]>> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken ct)
    {
        DocumentCalls.Add(texts);
        if (ThrowOnCall != null)
        {
            throw ThrowOnCall;
        }

        List<float[]> vectors = texts.Select(_ => CreateVector()).ToList();
        return Task.FromResult(vectors);
    }

    public Task<float[]> EmbedQueryAsync(string text, CancellationToken ct)
    {
        if (ThrowOnCall != null)
        {
            throw ThrowOnCall;
        }

        return Task.FromResult(CreateVector());
    }
}
