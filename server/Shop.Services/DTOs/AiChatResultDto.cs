// התשובה של ai-service ל-POST /chat (API.md §2).
namespace Shop.Services.DTOs;

public record AiChatResultDto(
    string Reply,              // clean text, shown to the customer
    string ReplyWithMarkers,   // saved in history (card 2.4)
    List<int> ProductIds,      // cards are built from these ids (card 2.4)
    string Outcome);           // ok, tool_failure, limit_reached, llm_incomplete