using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Shop.Services.Exceptions;

namespace Shop.Api.Handlers;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        if (exception is ToolValidationException toolError)
        {
            _logger.LogWarning("Tool validation failed: {Error} {Field} {Message}",
                toolError.Error, toolError.Field, toolError.Message);

            var problem = new ProblemDetails { Status = 400, Title = "Bad Request" };
            // Extensions are written at the top level of the JSON (the API.md contract)
            problem.Extensions["error"] = toolError.Error;
            problem.Extensions["message"] = toolError.Message;
            if (toolError.Field != null) problem.Extensions["field"] = toolError.Field;
            if (toolError.Allowed != null) problem.Extensions["allowed"] = toolError.Allowed;

            httpContext.Response.StatusCode = 400;
            await httpContext.Response.WriteAsJsonAsync(problem, ct);
            return true;
        }

        // Anything else: log the full exception, return no internal details
        _logger.LogError(exception, "Unhandled exception");
        var serverError = new ProblemDetails { Status = 500, Title = "Internal Server Error" };
        httpContext.Response.StatusCode = 500;
        await httpContext.Response.WriteAsJsonAsync(serverError, ct);
        return true;
    }
}