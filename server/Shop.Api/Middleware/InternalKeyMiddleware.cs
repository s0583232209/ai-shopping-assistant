using System.Security.Cryptography;
using System.Text;

namespace Shop.Api.Middleware;

public class InternalKeyMiddleware
{
    private const string HeaderName = "X-Internal-Key";
    private readonly RequestDelegate _next;
    private readonly byte[] _expectedKey;

    public InternalKeyMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        string? key = configuration["INTERNAL_API_KEY"];
        if (string.IsNullOrEmpty(key))
        {
            // Fail at startup, not on the first request
            throw new InvalidOperationException("INTERNAL_API_KEY is not configured.");
        }
        _expectedKey = Encoding.UTF8.GetBytes(key);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/tools"))
        {
            await _next(context);
            return;
        }

        byte[] providedKey = Encoding.UTF8.GetBytes(context.Request.Headers[HeaderName].ToString());
        if (!CryptographicOperations.FixedTimeEquals(providedKey, _expectedKey))
        {
            context.Response.StatusCode = 401;
            return;   // request stops here
        }

        await _next(context);
    }
}