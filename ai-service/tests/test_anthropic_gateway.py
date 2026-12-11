# בדיקות llm_gateway בלי רשת ובלי עלות: תשובות Message נבנות ביד, ולקוח Anthropic מוחלף במדומה (SPEC §5.7).

import pytest
from anthropic.types import Message, TextBlock, ThinkingBlock, ToolUseBlock, Usage

from app.config import Settings, get_settings
from app.llm_gateway import (
    AnthropicGateway,
    LlmUsage,
    ToolCall,
    create_gateway,
    estimate_cost_usd,
    to_llm_response,
)


def make_message(content: list, stop_reason: str, usage: Usage | None = None) -> Message:
    return Message(
        id="msg_test",
        type="message",
        role="assistant",
        model="claude-haiku-5-5",
        content=content,
        stop_reason=stop_reason,
        usage=usage or Usage(input_tokens=100, output_tokens=20),
    )


TOOL_USE_MESSAGE = make_message(
    [
        ThinkingBlock(type="thinking", thinking="", signature="sig-1"),
        TextBlock(type="text", text="אבדוק במלאי."),
        ToolUseBlock(
            type="tool_use",
            id="toolu_01",
            name="search_products",
            input={"color": "לבן", "size": "38", "maxPrice": 300},
        ),
    ],
    stop_reason="tool_use",
)


class FakeMessages:
    """מחליף את client.messages: שומר את הפרמטרים שנשלחו ומחזיר תשובה קבועה."""

    def __init__(self, reply: Message):
        self.reply = reply
        self.sent: dict = {}

    async def create(self, **kwargs) -> Message:
        self.sent = kwargs
        return self.reply


class FakeAnthropicClient:
    def __init__(self, reply: Message):
        self.messages = FakeMessages(reply)


def test_tool_use_message_is_translated():
    response = to_llm_response(TOOL_USE_MESSAGE)

    assert response.stop_reason == "tool_use"
    assert response.text == "אבדוק במלאי."
    assert response.tool_calls == [
        ToolCall(id="toolu_01", name="search_products", input={"color": "לבן", "size": "38", "maxPrice": 300})
    ]


def test_raw_content_is_the_original_content_including_thinking():
    # בלי העתקה ובלי סינון: אותו אובייקט בדיוק, כולל בלוק ה-thinking (D-57)
    response = to_llm_response(TOOL_USE_MESSAGE)

    assert response.raw_content is TOOL_USE_MESSAGE.content
    assert response.raw_content[0].type == "thinking"


def test_text_blocks_are_joined_and_no_tool_calls():
    message = make_message(
        [TextBlock(type="text", text="מצאתי "), TextBlock(type="text", text="נעל אחת.")],
        stop_reason="end_turn",
    )

    response = to_llm_response(message)

    assert response.text == "מצאתי נעל אחת."
    assert response.tool_calls == []


def test_usage_with_missing_cache_fields_becomes_zero():
    message = make_message([TextBlock(type="text", text="x")], "end_turn", Usage(input_tokens=7, output_tokens=3))

    assert to_llm_response(message).usage == LlmUsage(
        input_tokens=7, output_tokens=3, cache_read_tokens=0, cache_write_tokens=0
    )


@pytest.mark.anyio
async def test_complete_sends_model_and_parameters_from_settings():
    # כל הפרמטרים מגיעים מההגדרות, ולכן החלפת מודל לא דורשת שינוי קוד (D-02, D-56)
    settings = Settings(LLM_MODEL="claude-sonnet-5-5", LLM_MAX_TOKENS=2048, LLM_EFFORT="low")
    client = FakeAnthropicClient(TOOL_USE_MESSAGE)
    gateway = AnthropicGateway(settings, client=client)
    tools = [{"name": "search_products", "description": "d", "input_schema": {"type": "object"}}]
    messages = [{"role": "user", "content": "שלום"}]

    response = await gateway.complete("system text", messages, tools)

    assert client.messages.sent == {
        "model": "claude-sonnet-5-5",
        "max_tokens": 2048,
        "output_config": {"effort": "low"},
        "system": "system text",
        "messages": messages,
        "tools": tools,
    }
    assert response.tool_calls[0].name == "search_products"


def test_create_gateway_returns_anthropic_by_default():
    # יצירת AsyncAnthropic לא פונה לרשת, ולכן הבדיקה בטוחה
    assert isinstance(create_gateway(get_settings()), AnthropicGateway)


def test_create_gateway_with_unknown_provider_fails():
    with pytest.raises(ValueError):
        create_gateway(Settings(LLM_PROVIDER="other"))


def test_estimate_cost_uses_prices_from_settings():
    usage = LlmUsage(input_tokens=1_000_000, output_tokens=1_000_000, cache_read_tokens=0, cache_write_tokens=0)

    # ברירות המחדל: 0.10 לקלט ו-0.50 לפלט, לכל מיליון טוקנים
    assert estimate_cost_usd(usage, get_settings()) == pytest.approx(0.60)
    assert estimate_cost_usd(usage, Settings(LLM_INPUT_PRICE_PER_MTOK=2, LLM_OUTPUT_PRICE_PER_MTOK=10)) == pytest.approx(12)


def test_real_client_gets_timeout_and_retries_from_settings():
    # D-127: סבב אחד נכנס בזמן שה-server מחכה. יצירת הלקוח לא פונה לרשת.
    settings = Settings(LLM_TIMEOUT_SECONDS=12, LLM_MAX_RETRIES=0)
    gateway = AnthropicGateway(settings)
    assert gateway._client.timeout == 12
    assert gateway._client.max_retries == 0
