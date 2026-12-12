# הלולאה מול המודל: שולחת את השאלה ל-Claude, מפעילה את ה-Tools שהוא מבקש, ומחזירה לו את התוצאות,
# עד שהוא עונה בטקסט (D-57, SPEC §5.3, ARCHITECTURE §9). הקובץ היחיד שמכיר את שני השערים.
# כל עצירה שאינה תשובה תקינה מחזירה הודעה קבועה מהקוד (SPEC §7):
#   תקלת מערכת מול ה-server   -> tool_failure    (D-13)
#   יותר מ-MAX_TOOL_CALLS       -> limit_reached   (D-14, D-121)
#   המודל עצר באמצע             -> llm_incomplete  (D-55)
# כשל מול Anthropic לא נתפס כאן: FastAPI מחזיר 500 (D-54).
# סימוני המוצרים [P12] נבדקים מול המזהים שהגיעו מתוצאות ה-Tools באותה שאלה (D-15).

import json
import logging

from app.config import Settings
from app.llm_gateway import LlmGateway, LlmUsage, estimate_cost_usd
from app.markers import extract_products
from app.messages import LIMIT_REACHED, LLM_INCOMPLETE, TOOL_FAILURE
from app.prompt_builder import build_system
from app.schemas import ChatResponse, HistoryMessage
from app.tools_gateway import ToolResult, ToolsGateway, ToolSystemError

# המודל עצר לפני שסיים: נגמרו הטוקנים, או שהוא סירב לענות (D-55)
INCOMPLETE_STOP_REASONS = ("max_tokens", "refusal")

logger = logging.getLogger("ai_service.chat")


class ChatLoop:
    def __init__(self, llm: LlmGateway, tools: ToolsGateway, settings: Settings):
        # התלויות מועברות בבנאי (D-50). בבדיקות מעבירים FakeLlm ו-FakeToolsGateway.
        self.llm = llm
        self.tools = tools
        self.settings = settings

    async def run(self, history: list[HistoryMessage], message: str) -> ChatResponse:
        usage = LlmUsage(input_tokens=0, output_tokens=0, cache_read_tokens=0, cache_write_tokens=0)
        tool_calls = 0
        # המזהים שהופיעו בתוצאות ה-Tools בשאלה הזו. רק להם מותר לקבל כרטיס (D-15).
        # מתחיל ריק בכל בקשה: מזהה מתשובה קודמת בהיסטוריה לא נחשב, כי המחיר והמלאי שלו לא נבדקו עכשיו.
        allowed_ids: set[int] = set()

        # 1. מה המודל צריך לדעת: אילו Tools יש (נשמר אחרי הפעם הראשונה), ואילו ערכים חוקיים (בכל בקשה, D-09).
        # בלי הסכמות או בלי הערכים החוקיים אי אפשר לענות לפי המלאי, ולכן לא קוראים למודל בכלל (D-13).
        try:
            tool_schemas = await self.tools.get_schemas()
            facets = await self.tools.get_facets()
        except ToolSystemError:
            return self._stop(TOOL_FAILURE, "tool_failure", usage, tool_calls)
        system = build_system(facets)

        # 2. השיחה עד עכשיו, ובסופה השאלה החדשה. ה-API מצפה למילונים עם role ו-content.
        # תשובות קודמות של העוזר מגיעות עם הסימונים [P12], ועוברות למודל כמו שהן.
        # כך הוא יודע ש"את זה" הוא מוצר 12, ויכול לקרוא ל-get_product_details עם המזהה הנכון (D-17).
        messages: list[dict] = [{"role": item.role, "content": item.content} for item in history]
        messages.append({"role": "user", "content": message})

        # 3. כל סבב: המודל עונה בטקסט (סוף), או מבקש Tools (מפעילים ושולחים לו את התוצאות)
        while True:
            response = await self.llm.complete(system, messages, tool_schemas)
            usage = add_usage(usage, response.usage)

            # נבדק לפני הבקשות ל-Tools: תשובה שנקטעה יכולה להכיל בקשה ל-Tool שלא נגמרה,
            # ולא מחזירים ללקוח חצי משפט (D-55)
            if response.stop_reason in INCOMPLETE_STOP_REASONS:
                return self._stop(LLM_INCOMPLETE, "llm_incomplete", usage, tool_calls)

            if not response.tool_calls:
                # התשובה הסופית: מסננים את הסימונים מול המזהים שהגיעו מה-Tools (D-15).
                # reply הולך ללקוח בלי סימונים, ו-reply_with_markers נשמר בהיסטוריה עם הסימונים התקינים.
                markers = extract_products(response.text, allowed_ids)
                result = ChatResponse(
                    reply=markers.clean_text,
                    reply_with_markers=markers.marked_text,
                    product_ids=markers.product_ids,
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
                    return self._stop(LIMIT_REACHED, "limit_reached", usage, tool_calls)
                try:
                    tool_result = await self.tools.call(call.name, call.input)
                except ToolSystemError:
                    # המודל לא יכול לתקן תקלת מערכת, ולכן לא קוראים לו שוב (D-13).
                    # 400 לא מגיע לכאן: הוא חוזר כ-ToolResult עם is_error, והמודל מתקן.
                    return self._stop(TOOL_FAILURE, "tool_failure", usage, tool_calls)
                # תוצאת שגיאה (400) לא מכילה מוצרים, ולכן לא אוספים ממנה מזהים
                if not tool_result.is_error:
                    allowed_ids |= collect_product_ids(tool_result.content)
                results.append(tool_result_block(call.id, tool_result))

            # כל התוצאות של הסבב חוזרות בהודעת user אחת (D-57)
            messages.append({"role": "user", "content": results})

    def _stop(self, text: str, outcome: str, usage: LlmUsage, tool_calls: int) -> ChatResponse:
        # עצירה עם הודעה קבועה. גם היא נרשמת בשורת הסיכום, עם הטוקנים שכבר נוצלו עד עכשיו.
        result = fixed_response(text, outcome)
        self._log_summary(outcome, usage, tool_calls)
        return result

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


def collect_product_ids(tool_result: dict) -> set[int]:
    # אוסף את מזהי המוצרים מתוצאה של Tool. זה המקום היחיד ב-ai-service שמכיר את מבנה התוצאות (ai-service/CLAUDE.md):
    #   search_products      -> {"matches": [{"productId": 12, ...}], "alternatives": [{"productId": 17, ...}]}
    #   get_product_details  -> {"productId": 12, ...}
    # שדה שחסר מדולג בשקט: Tool אחר, או תוצאה בלי התאמות, פשוט לא תורמים מזהים.
    ids: set[int] = set()
    for key in ("matches", "alternatives"):
        for item in tool_result.get(key, []):
            ids.add(item["productId"])
    if "productId" in tool_result:
        ids.add(tool_result["productId"])
    return ids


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
