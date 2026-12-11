# מימושים מדומים לשני השערים, לבדיקות הלולאה בלי רשת ובלי עלות (D-50, SPEC §5.9).
# כל אחד שומר מה נשלח אליו, כדי שהבדיקה תוכל לבדוק בדיוק מה הלולאה עשתה.

from app.llm_gateway import LlmGateway, LlmResponse, LlmUsage, ToolCall
from app.tools_gateway import ToolResult, ToolSystemError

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

    def __init__(
        self,
        results: dict[str, ToolResult],
        facets: dict | None = None,
        fail_on: str | None = None,
    ):
        self.results = results
        self.facets = facets or DEFAULT_FACETS
        # "schemas", ‏"facets" או "call": הפעולה הזו זורקת ToolSystemError, כמו תקלת מערכת ב-server
        self.fail_on = fail_on
        self.calls: list[tuple[str, dict]] = []
        self.facets_requests = 0

    async def get_schemas(self) -> list[dict]:
        if self.fail_on == "schemas":
            raise ToolSystemError("GET /tools/schema returned 500")
        return DEFAULT_SCHEMAS

    async def get_facets(self) -> dict:
        self.facets_requests += 1
        if self.fail_on == "facets":
            raise ToolSystemError("GET /tools/facets returned 500")
        return self.facets

    async def call(self, name: str, input: dict) -> ToolResult:
        self.calls.append((name, input))
        if self.fail_on == "call":
            raise ToolSystemError(f"POST /tools/{name} timed out")
        return self.results[name]


class FailingLlm(LlmGateway):
    """כשל מול ספק ה-LLM (אחרי הניסיונות החוזרים של ה-SDK). הלולאה לא תופסת אותו (D-54)."""

    async def complete(self, system: str, messages: list, tools: list) -> LlmResponse:
        raise RuntimeError("LLM provider is unavailable")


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


def stopped_response(stop_reason: str) -> LlmResponse:
    # המודל עצר באמצע (max_tokens או refusal), עם טקסט חלקי ובקשה ל-Tool שלא נגמרה
    return LlmResponse(
        stop_reason=stop_reason,
        text="חצי משפט",
        tool_calls=[ToolCall(id="toolu_cut", name="search_products", input={})],
        raw_content=[{"type": "text", "text": "חצי משפט"}],
        usage=USAGE,
    )
