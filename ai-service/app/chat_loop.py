# הלולאה מול המודל: שולחת את השאלה ל-Claude, מפעילה את ה-Tools שהוא מבקש, ומחזירה לו את התוצאות,
# עד שהוא עונה בטקסט (D-57, SPEC §5.3, ARCHITECTURE §9). הקובץ היחיד שמכיר את שני השערים.
# בכרטיס 2.2: המסלול התקין ומגבלת הקריאות (D-121). מסלולי הכשל ב-2.3, והסימונים ב-2.4.

import json
import logging

from app.config import Settings
from app.llm_gateway import LlmGateway, LlmUsage, estimate_cost_usd
from app.messages import LIMIT_REACHED
from app.prompt_builder import build_system
from app.schemas import ChatResponse, HistoryMessage
from app.tools_gateway import ToolResult, ToolsGateway

logger = logging.getLogger("ai_service.chat")


class ChatLoop:
    def __init__(self, llm: LlmGateway, tools: ToolsGateway, settings: Settings):
        # התלויות מועברות בבנאי (D-50). בבדיקות מעבירים FakeLlm ו-FakeToolsGateway.
        self.llm = llm
        self.tools = tools
        self.settings = settings

    async def run(self, history: list[HistoryMessage], message: str) -> ChatResponse:
        # 1. מה המודל צריך לדעת: אילו Tools יש (נשמר אחרי הפעם הראשונה), ואילו ערכים חוקיים (בכל בקשה, D-09)
        tool_schemas = await self.tools.get_schemas()
        facets = await self.tools.get_facets()
        system = build_system(facets)

        # 2. השיחה עד עכשיו, ובסופה השאלה החדשה. ה-API מצפה למילונים עם role ו-content.
        messages: list[dict] = [{"role": item.role, "content": item.content} for item in history]
        messages.append({"role": "user", "content": message})

        usage = LlmUsage(input_tokens=0, output_tokens=0, cache_read_tokens=0, cache_write_tokens=0)
        tool_calls = 0

        # 3. כל סבב: המודל עונה בטקסט (סוף), או מבקש Tools (מפעילים ושולחים לו את התוצאות)
        while True:
            response = await self.llm.complete(system, messages, tool_schemas)
            usage = add_usage(usage, response.usage)

            if not response.tool_calls:
                # בכרטיס 2.4 כאן יחולצו הסימונים [P12]. בינתיים הטקסט חוזר כמו שהוא.
                result = ChatResponse(
                    reply=response.text,
                    reply_with_markers=response.text,
                    product_ids=[],
                    outcome="ok",
                )
                self._log_summary(result.outcome, usage, tool_calls)
                return result

            # תשובת המודל חוזרת להיסטוריה בלי שום שינוי, כולל בלוקי thinking (D-57)
            messages.append({"role": "assistant", "content": response.raw_content})

            results = []
            # כמה Tools באותו סבב רצים לפי הסדר, וכל אחד נספר בנפרד (D-57)
            for call in response.tool_calls:
                tool_calls += 1
                if tool_calls > self.settings.max_tool_calls:
                    # הגבול נאכף בקוד, ולא בפרומפט (D-01, D-14, D-121)
                    result = fixed_response(LIMIT_REACHED, "limit_reached")
                    self._log_summary(result.outcome, usage, tool_calls)
                    return result
                tool_result = await self.tools.call(call.name, call.input)
                results.append(tool_result_block(call.id, tool_result))

            # כל התוצאות של הסבב חוזרות בהודעת user אחת (D-57)
            messages.append({"role": "user", "content": results})

    def _log_summary(self, outcome: str, usage: LlmUsage, tool_calls: int) -> None:
        # שורה אחת לכל בקשה: כמה עלתה ואיך הסתיימה (D-53)
        logger.info(
            "chat summary",
            extra={
                "outcome": outcome,
                "toolCalls": tool_calls,
                "inputTokens": usage.input_tokens,
                "outputTokens": usage.output_tokens,
                "costUsd": estimate_cost_usd(usage, self.settings),
            },
        )


def tool_result_block(tool_use_id: str, result: ToolResult) -> dict:
    # הבלוק שמחזיר למודל תוצאה של Tool. ‏tool_use_id מחבר אותו לבקשה המתאימה של המודל.
    # התוכן נשלח כ-JSON בטקסט. ‏ensure_ascii=False שומר את העברית קריאה, וגם חוסך טוקנים.
    return {
        "type": "tool_result",
        "tool_use_id": tool_use_id,
        "content": json.dumps(result.content, ensure_ascii=False),
        # True רק ב-400: המודל רואה את השגיאה ויכול לתקן את הקלט (D-13)
        "is_error": result.is_error,
    }


def fixed_response(text: str, outcome: str) -> ChatResponse:
    # תשובה קבועה מהקוד, במקום תשובת המודל. בלי מוצרים, כי אין תשובה שאפשר לסמוך עליה.
    return ChatResponse(reply=text, reply_with_markers=text, product_ids=[], outcome=outcome)


def add_usage(total: LlmUsage, more: LlmUsage) -> LlmUsage:
    # סכום הטוקנים מכל הסבבים של אותה בקשה
    return LlmUsage(
        input_tokens=total.input_tokens + more.input_tokens,
        output_tokens=total.output_tokens + more.output_tokens,
        cache_read_tokens=total.cache_read_tokens + more.cache_read_tokens,
        cache_write_tokens=total.cache_write_tokens + more.cache_write_tokens,
    )
