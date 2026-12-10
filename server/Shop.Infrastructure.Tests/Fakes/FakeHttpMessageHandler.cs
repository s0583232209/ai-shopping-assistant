// מחליף את הרשת בבדיקות: כל בקשה של HttpClient נעצרת כאן ולא יוצאת מהמחשב.
// שומר את הבקשה ואת הגוף שלה, ומחזיר את מה שהבדיקה קבעה (תשובה, חריגה, או המתנה עד ביטול).
namespace Shop.Infrastructure.Tests.Fakes;

public class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _respond;

    // כל הבקשות שהגיעו, והגוף של כל אחת (נקרא מיד, לפני שהבקשה נסגרת)
    public List<HttpRequestMessage> Requests { get; } = new();
    public List<string> RequestBodies { get; } = new();

    public FakeHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
    {
        _respond = respond;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
                                                                 CancellationToken cancellationToken)
    {
        Requests.Add(request);
        RequestBodies.Add(request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
        return await _respond(request, cancellationToken);
    }
}
