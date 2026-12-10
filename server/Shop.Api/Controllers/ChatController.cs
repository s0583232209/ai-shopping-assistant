// POST /api/chat (API.md §1): מקבל הודעה מה-client ומעביר ל-ChatService.
// Controller דק: מקבל, קורא לשירות, מחזיר. שגיאות עולות ל-GlobalExceptionHandler (D-73).
using Microsoft.AspNetCore.Mvc;
using Shop.Services.Classes;
using Shop.Services.DTOs;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatController : ControllerBase
{
    private readonly ChatService _chatService;

    public ChatController(ChatService chatService)
    {
        _chatService = chatService;
    }

    [HttpPost]
    public async Task<IActionResult> PostAsync([FromBody] ChatRequestDto request, CancellationToken ct)
    {
        // TraceIdentifier holds the X-Request-Id, set by RequestIdMiddleware (D-47)
        ChatResponseDto response = await _chatService.HandleAsync(request, HttpContext.TraceIdentifier, ct);
        return Ok(response);
    }
}