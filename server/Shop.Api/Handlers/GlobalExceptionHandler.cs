using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Shop.Services.Exceptions;
using Shop.Services.Classes;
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
        if (exception is ChatValidationException chatError)
        {
            _logger.LogWarning("Chat request rejected: {Error} {Message}", chatError.Error, chatError.Message);

            var problem = new ProblemDetails { Status = 400, Title = "Bad Request" };
            problem.Extensions["error"] = chatError.Error;
            problem.Extensions["message"] = chatError.Message;

            httpContext.Response.StatusCode = 400;
            await httpContext.Response.WriteAsJsonAsync(problem, ct);
            return true;
        }

        if (exception is AiServiceUnavailableException aiError)
        {
            // The real reason (timeout, network, status) is in the exception and its inner exception
            _logger.LogError(aiError, "ai-service unavailable");

            // The customer gets only the fixed text (D-34, D-109)
            var problem = new ProblemDetails { Status = 503, Title = "Service Unavailable" };
            problem.Extensions["error"] = "AI_UNAVAILABLE";
            problem.Extensions["message"] = ErrorMessages.AiUnavailable;

            httpContext.Response.StatusCode = 503;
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