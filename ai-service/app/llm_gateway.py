# השער של ai-service ל-LLM (D-02, D-56, SPEC §5.7). הקובץ היחיד שמייבא את anthropic.
# שאר הקוד עובד רק עם LlmResponse שמוגדר כאן, ולכן החלפת ספק היא מימוש חדש של LlmGateway, בלי שינוי בלולאה.

import logging
import time
from abc import ABC, abstractmethod
from dataclasses import asdict, dataclass
from typing import Any

from anthropic import AsyncAnthropic, DefaultAsyncHttpxClient
from anthropic.types import Message
from pydantic import BaseModel

from app.config import Settings
from app.tls import create_ssl_context

logger = logging.getLogger("ai_service.llm")


@dataclass
class ToolCall:
    # בקשה של המודל להפעיל Tool. ‏id מחבר בין הבקשה לבין התוצאה שנחזיר (tool_use_id).
    id: str
    name: str
    input: dict


@dataclass
class LlmUsage:
    input_tokens: int
    output_tokens: int
    cache_read_tokens: int
    cache_write_tokens: int


@dataclass
class LlmResponse:
    # end_turn: המודל סיים. ‏tool_use: הוא מבקש להפעיל Tools.
    # max_tokens / refusal: המודל עצר באמצע, והלולאה מחזירה llm_incomplete (D-55).
    stop_reason: str
    # כל בלוקי הטקסט של התשובה, מחוברים
    text: str
    tool_calls: list[ToolCall]
    # התוכן המקורי של התשובה, כולל בלוקי thinking. חוזר למודל בסבב הבא בלי שום שינוי (D-57).
    raw_content: list
    usage: LlmUsage


class LlmGateway(ABC):
    """החוזה של כל ספק LLM. הלולאה מכירה רק אותו, והבדיקות יורשות ממנו מימוש מדומה (FakeLlm)."""

    @abstractmethod
    async def complete(self, system: str, messages: list, tools: list) -> LlmResponse: ...


class AnthropicGateway(LlmGateway):
    def __init__(self, settings: Settings, client: AsyncAnthropic | None = None):
        self._settings = settings
        # בבדיקות מעבירים client מדומה, ואז אין רשת. אחרת נוצר לקוח אמיתי.
        # timeout: ברירת המחדל של ה-SDK היא 10 דקות, ארוך מדי לצ'אט (D-56).
        self._client = client or AsyncAnthropic(
            api_key=settings.anthropic_api_key.get_secret_value(),
            timeout=settings.llm_timeout_seconds,
            # ניסיון חוזר אחד ולא שניים, כדי שסבב לא יחרוג מהזמן שה-server מחכה (D-127)
            max_retries=settings.llm_max_retries,
            # לקוח ה-HTTP של ה-SDK, עם הקשר ה-TLS שלנו במקום ברירת המחדל (D-124).
            # DefaultAsyncHttpxClient שומר על ההגדרות של ה-SDK (חיבורים, ‏keep-alive), ומשנה רק את verify.
            http_client=DefaultAsyncHttpxClient(verify=create_ssl_context()),
        )

    async def complete(self, system: str, messages: list, tools: list) -> LlmResponse:
        # הפרומפט המלא נרשם בכל סבב (D-53)
        logger.info(
            "llm request",
            extra={
                "model": self._settings.llm_model,
                "system": system,
                "messages": to_plain(messages),
                "tools": tools,
            },
        )
        started = time.perf_counter()

        # בלי thinking: ב-Haiku 5.5 החשיבה האדפטיבית פעילה כברירת מחדל, ו-effort קובע כמה לחשוב (D-56)
        message = await self._client.messages.create(
            model=self._settings.llm_model,
            max_tokens=self._settings.llm_max_tokens,
            output_config={"effort": self._settings.llm_effort},
            system=system,
            messages=messages,
            # הסכמות כמו שהגיעו מ-/tools/schema: ‏name, ‏description, ‏input_schema (D-12)
            tools=tools,
        )

        response = to_llm_response(message)
        # התשובה הגולמית והטוקנים (D-53)
        logger.info(
            "llm response",
            extra={
                "stopReason": response.stop_reason,
                "content": to_plain(message.content),
                "usage": asdict(response.usage),
                "durationMs": round((time.perf_counter() - started) * 1000),
            },
        )
        return response


def to_llm_response(message: Message) -> LlmResponse:
    """מתרגם תשובה של ה-SDK למבנה שלנו. פונקציה נפרדת, כדי לבדוק אותה בלי רשת."""
    # content הוא רשימת בלוקים. לכל בלוק יש type: ‏thinking, ‏text או tool_use.
    text = "".join(block.text for block in message.content if block.type == "text")
    tool_calls = [
        ToolCall(id=block.id, name=block.name, input=block.input)
        for block in message.content
        if block.type == "tool_use"
    ]
    usage = LlmUsage(
        input_tokens=message.usage.input_tokens,
        output_tokens=message.usage.output_tokens,
        # שדות ה-cache יכולים להגיע כ-None כשאין שימוש במטמון
        cache_read_tokens=message.usage.cache_read_input_tokens or 0,
        cache_write_tokens=message.usage.cache_creation_input_tokens or 0,
    )
    return LlmResponse(
        stop_reason=message.stop_reason or "",
        text=text,
        tool_calls=tool_calls,
        raw_content=message.content,
        usage=usage,
    )


def create_gateway(settings: Settings) -> LlmGateway:
    # בחירת הספק לפי LLM_PROVIDER (D-02). ספק חדש = מחלקה חדשה ושורה כאן.
    if settings.llm_provider == "anthropic":
        return AnthropicGateway(settings)
    # ערך לא מוכר נכשל כבר בעליית השירות, ולא בבקשה הראשונה
    raise ValueError(f"Unknown LLM_PROVIDER: {settings.llm_provider}")


def estimate_cost_usd(usage: LlmUsage, settings: Settings) -> float:
    # הערכה ללוג בלבד, לפי המחירים ממשתני הסביבה (D-56).
    # לא משתמשים ב-prompt caching, ולכן טוקני ה-cache הם 0 ולא נכנסים לחישוב.
    return (
        usage.input_tokens * settings.llm_input_price_per_mtok
        + usage.output_tokens * settings.llm_output_price_per_mtok
    ) / 1_000_000


def to_plain(value: Any) -> Any:
    # הבלוקים של ה-SDK הם אובייקטים של pydantic, ו-JSON של הלוג לא יודע לכתוב אותם.
    # ממירים אותם (גם בתוך רשימות ומילונים) למילונים רגילים. משמש רק ללוג.
    if isinstance(value, BaseModel):
        return value.model_dump(mode="json", exclude_none=True)
    if isinstance(value, list):
        return [to_plain(item) for item in value]
    if isinstance(value, dict):
        return {key: to_plain(item) for key, item in value.items()}
    return value
