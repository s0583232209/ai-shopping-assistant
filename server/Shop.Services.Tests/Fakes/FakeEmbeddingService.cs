// שירות embeddings מזויף (D-78): Cohere לא נקרא באמת בבדיקות (פריט 5 בצ'קליסט של 2.1).
// מחזיר וקטור קבוע, שומר כל טקסט שנשלח, ויכול לזרוק חריגה כדי לבדוק את ההתנהגות כש-Cohere לא זמין (D-115).
using Shop.Services.Interfaces;

namespace Shop.Services.Tests.Fakes;

public class FakeEmbeddingService : IEmbeddingService
{
    // הווקטור שחוזר לכל טקסט. קצר בכוונה: Services לא בודק את האורך, רק מעביר אותו הלאה
    public static readonly float[] Vector = { 0.1f, 0.2f, 0.3f };

    // כל הטקסטים שנשלחו ל-EmbedQueryAsync, לפי הסדר
    public List<string> QueryTexts { get; } = new();

    // כל הקריאות ל-EmbedDocumentsAsync. כל קריאה היא רשימת טקסטים
    public List<IReadOnlyList<string>> DocumentCalls { get; } = new();

    // אם נקבע, כל קריאה זורקת את החריגה הזו במקום להחזיר וקטור
    public Exception? ThrowOnCall { get; set; }

    public Task<float[]> EmbedQueryAsync(string text, CancellationToken ct)
    {
        QueryTexts.Add(text);
        if (ThrowOnCall != null)
        {
            throw ThrowOnCall;
        }

        return Task.FromResult(Vector);
    }

    public Task<List<float[]>> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken ct)
    {
        DocumentCalls.Add(texts);
        if (ThrowOnCall != null)
        {
            throw ThrowOnCall;
        }

        List<float[]> vectors = texts.Select(_ => Vector).ToList();
        return Task.FromResult(vectors);
    }
}
