using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop.Services.Classes;
using Shop.Services.DTOs;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/chat")]
[EnableRateLimiting("chat")]   // 20 messages a minute per IP (D-20). The policy is defined in Program.cs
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