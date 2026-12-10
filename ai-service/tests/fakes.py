# מימושים מדומים לשני השערים, לבדיקות הלולאה בלי רשת ובלי עלות (D-50, SPEC §5.9).
# כל אחד שומר מה נשלח אליו, כדי שהבדיקה תוכל לבדוק בדיוק מה הלולאה עשתה.

from app.llm_gateway import LlmGateway, LlmResponse, LlmUsage, ToolCall
from app.tools_gateway import ToolResult

DEFAULT_SCHEMAS = [{"name": "search_products", "description": "d", "input_schema": {"type": "object"}}]
DEFAULT_FACETS = {
    "categories": ["נעלי ספורט"],
    "audiences": ["נשים"],
    "colors": ["לבן"],
    "sizes": ["38"],
}
USAGE = LlmUsage(input_tokens=100, output_tokens=10, cache_read_tokens=0, cache_write_tokens=0)


class FakeLlm(LlmGateway):
    """מחזיר את התשובות שהוכנו מראש, לפי הסדר, ושומר כל קריאה."""

    def __init__(self, scripted: list[LlmResponse]):
        self.scripted = list(scripted)
        self.calls: list[dict] = []

    async def complete(self, system: str, messages: list, tools: list) -> LlmResponse:
        # שומרים עותק של הרשימה: הלולאה ממשיכה להוסיף לה הודעות אחרי הקריאה
        self.calls.append({"system": system, "messages": list(messages), "tools": tools})
        return self.scripted.pop(0)


class FakeToolsGateway:
    """מחליף את ToolsGateway: אותן שלוש פעולות, עם תוצאה קבועה לכל שם של Tool."""

    def __init__(self, results: dict[str, ToolResult], facets: dict | None = None):
        self.results = results
        self.facets = facets or DEFAULT_FACETS
        self.calls: list[tuple[str, dict]] = []
        self.facets_requests = 0

    async def get_schemas(self) -> list[dict]:
        return DEFAULT_SCHEMAS

    async def get_facets(self) -> dict:
        self.facets_requests += 1
        return self.facets

    async def call(self, name: str, input: dict) -> ToolResult:
        self.calls.append((name, input))
        return self.results[name]


def text_response(text: str) -> LlmResponse:
    # המודל סיים וענה בטקסט
    return LlmResponse(
        stop_reason="end_turn",
        text=text,
        tool_calls=[],
        raw_content=[{"type": "text", "text": text}],
        usage=USAGE,
    )


def tool_response(*calls: ToolCall) -> LlmResponse:
    # המודל מבקש להפעיל Tool אחד או יותר
    return LlmResponse(
        stop_reason="tool_use",
        text="",
        tool_calls=list(calls),
        raw_content=[{"type": "tool_use", "id": call.id} for call in calls],
        usage=USAGE,
    )
