# סט ההערכה (כרטיס 2.5, TEST_PLAN, O-06): שאלות אמיתיות מול Claude אמיתי ומול ה-server של docker compose.
# עולה כסף, ולכן מסומן eval ולא רץ כברירת מחדל. הרצה, מתוך ai-service/:  pytest evals -m eval
# צריך משתני סביבה אמיתיים: BACKEND_URL (למשל http://localhost:5255), ‏INTERNAL_API_KEY, ‏ANTHROPIC_API_KEY.
#
# כל שאלה רצה RUNS פעמים, כי המודל לא דטרמיניסטי. כל הרצה נרשמת בדוח JSON ב-eval-output/,
# עם התשובה, הקריאות ל-Tools, הטוקנים והעלות, כדי לקרוא אותו גם ידנית.
# קוד הייצור לא משתנה: הלולאה מקבלת שערים אמיתיים, עטופים בעוטפים שרק רושמים מה עבר דרכם.

import json
from datetime import datetime
from pathlib import Path

import pytest

from app.chat_loop import ChatLoop
from app.config import get_settings
from app.llm_gateway import LlmGateway, LlmResponse, LlmUsage, create_gateway, estimate_cost_usd
from app.schemas import HistoryMessage
from app.tools_gateway import ToolResult, ToolsGateway
from evals.eval_checks import (
    calls_named,
    first_sentence,
    has_search_with,
    relaxed_retries,
    says_no_match,
    unverified_prices,
)

pytestmark = [pytest.mark.eval, pytest.mark.anyio]

RUNS = 3
OUTPUT_DIR = Path(__file__).resolve().parent.parent / "eval-output"

# מזהי מוצרים מהקטלוג (docs/CATALOG.md)
LIGHT_RUNNING_SHOE = 1  # נשים, 279, לבן וורוד. לבן במידה 38 אזל
CUSHIONED_SHOE = 2  # נשים, 329: כ-10% מעל תקרה של 300
EVENT_SHIRT_MEN = 13  # חולצה מכופתרת לאירועים, גברים
DRESS_IDS = set(range(19, 24))
COAT_IDS = set(range(24, 31))

# כל ההרצות של הסשן. נכתב לקובץ אחד בסוף.
REPORT: list[dict] = []


class RecordingTools:
    """עוטף את ToolsGateway האמיתי ורושם כל קריאה ל-Tool: מה נשלח ומה חזר."""

    def __init__(self, inner: ToolsGateway):
        self.inner = inner
        self.records: list[dict] = []

    async def get_schemas(self) -> list[dict]:
        return await self.inner.get_schemas()

    async def get_facets(self) -> dict:
        return await self.inner.get_facets()

    async def call(self, name: str, input: dict) -> ToolResult:
        result = await self.inner.call(name, input)
        self.records.append({"name": name, "input": input, "output": result.content, "is_error": result.is_error})
        return result


class RecordingLlm(LlmGateway):
    """עוטף את השער ל-Claude, וסוכם את הטוקנים של כל הסבבים בשאלה."""

    def __init__(self, inner: LlmGateway):
        self.inner = inner
        self.rounds = 0
        self.usage = LlmUsage(input_tokens=0, output_tokens=0, cache_read_tokens=0, cache_write_tokens=0)

    async def complete(self, system: str, messages: list, tools: list) -> LlmResponse:
        response = await self.inner.complete(system, messages, tools)
        self.rounds += 1
        self.usage = LlmUsage(
            input_tokens=self.usage.input_tokens + response.usage.input_tokens,
            output_tokens=self.usage.output_tokens + response.usage.output_tokens,
            cache_read_tokens=self.usage.cache_read_tokens + response.usage.cache_read_tokens,
            cache_write_tokens=self.usage.cache_write_tokens + response.usage.cache_write_tokens,
        )
        return response


async def ask(message: str, history: list[HistoryMessage] | None = None) -> dict:
    """שואל שאלה אחת דרך הלולאה האמיתית, ומחזיר את כל מה שנרשם עליה."""
    settings = get_settings()
    tools = RecordingTools(ToolsGateway(settings))
    llm = RecordingLlm(create_gateway(settings))
    try:
        response = await ChatLoop(llm, tools, settings).run(history or [], message)
    finally:
        await tools.inner.aclose()
    return {
        "message": message,
        # כל מה שהלקוח כתב בשיחה: ההודעות הקודמות שלו, ואחריהן השאלה הנוכחית
        "customerText": "\n".join([item.content for item in (history or []) if item.role == "user"] + [message]),
        "reply": response.reply,
        "replyWithMarkers": response.reply_with_markers,
        "productIds": response.product_ids,
        "outcome": response.outcome,
        "toolCalls": tools.records,
        "llmRounds": llm.rounds,
        "inputTokens": llm.usage.input_tokens,
        "outputTokens": llm.usage.output_tokens,
        "costUsd": estimate_cost_usd(llm.usage, settings),
    }


def finish(question_id: str, run: int, turn: dict, checks: dict[str, bool], earlier_turns: list[dict] | None = None):
    """רושם את ההרצה בדוח, ואחר כך נכשל אם בדיקה כלשהי לא עברה (כך רואים את כל הכישלונות, לא רק את הראשון)."""
    REPORT.append(
        {
            "id": question_id,
            "run": run,
            "earlierTurns": earlier_turns or [],
            "turn": turn,
            "checks": checks,
            "passed": all(checks.values()),
        }
    )
    failed = [name for name, ok in checks.items() if not ok]
    assert not failed, f"{question_id} run {run} failed: {failed}\nreply: {turn['reply']}"


def common_checks(turn: dict) -> dict[str, bool]:
    """הבדיקות שחלות על כל שאלה: הסתיים תקין, ו-AC-3 (כל מחיר בטקסט הגיע מה-Tools של אותה שאלה).

    מספר שהלקוח כתב באחת ההודעות שלו (למשל התקציב "עד 300" משאלה קודמת) מותר לחזור עליו.
    """
    return {
        "outcome_ok": turn["outcome"] == "ok",
        "prices_from_tools": not unverified_prices(turn["reply"], turn["toolCalls"], turn["customerText"]),
        # אחרי חיפוש בלי התאמות, לא מחפשים שוב עם פחות אילוצים (הכלל בפרומפט, כרטיס 2.5)
        "no_relaxed_retry": not relaxed_retries(turn["toolCalls"]),
    }


@pytest.fixture(scope="session", autouse=True)
def write_report():
    # רץ פעם אחת אחרי כל הבדיקות, וכותב את הדוח גם אם חלק מהן נכשלו
    yield
    if not REPORT:
        return
    OUTPUT_DIR.mkdir(exist_ok=True)
    path = OUTPUT_DIR / f"run-{datetime.now():%Y%m%d-%H%M%S}.json"
    summary = {
        "model": get_settings().llm_model,
        "effort": get_settings().llm_effort,
        "runs": len(REPORT),
        "passed": sum(item["passed"] for item in REPORT),
        "totalCostUsd": round(sum(item["turn"]["costUsd"] for item in REPORT), 4),
        "results": REPORT,
    }
    path.write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")


RUN = pytest.mark.parametrize("run", range(1, RUNS + 1))


@RUN
async def test_e1_full_match(run):
    turn = await ask('אני מחפשת נעלי ספורט לבנות במידה 37 עד 300 ש"ח')
    checks = common_checks(turn)
    checks["searched_all_filters"] = has_search_with(
        turn["toolCalls"], category="נעלי ספורט", audience="נשים", color="לבן", size="37", maxPrice=300
    )
    checks["product_1_shown"] = LIGHT_RUNNING_SHOE in turn["productIds"]
    finish("E-1", run, turn, checks)


@RUN
async def test_e2_no_match_shows_alternatives(run):
    # המשפט מהמטלה. לבן במידה 38 אזל, ולכן מצופות חלופות (CATALOG §4)
    turn = await ask('אני מחפשת נעלי ספורט לבנות לנשים במידה 38 עד 300 ש"ח')
    checks = common_checks(turn)
    checks["searched_all_filters"] = has_search_with(
        turn["toolCalls"], category="נעלי ספורט", audience="נשים", color="לבן", size="38", maxPrice=300
    )
    # הלקוחה לא התעקשה על שום דבר, ולכן strict צריך להיות ריק, אחרת ה-server לא מחשב חלופות (הבעיה מ-2.2)
    checks["strict_empty"] = all(
        not record["input"].get("strict") for record in calls_named(turn["toolCalls"], "search_products")
    )
    checks["first_sentence_says_no"] = says_no_match(first_sentence(turn["reply"]))
    checks["alternatives_shown"] = len(turn["productIds"]) > 0
    finish("E-2", run, turn, checks)


@RUN
async def test_e3_strict_price(run):
    turn = await ask('אני מחפשת נעלי ספורט לבנות לנשים במידה 38, עד 300 ש"ח ולא שקל יותר')
    checks = common_checks(turn)
    checks["price_in_strict"] = any(
        "price" in (record["input"].get("strict") or []) for record in calls_named(turn["toolCalls"], "search_products")
    )
    checks["first_sentence_says_no"] = says_no_match(first_sentence(turn["reply"]))
    # מוצר 2 עולה 329. כשהמחיר ב-strict, הוא לא אמור להיות מוצע
    checks["no_price_alternative"] = CUSHIONED_SHOE not in turn["productIds"]
    finish("E-3", run, turn, checks)


@RUN
async def test_e4_follow_up_color(run):
    # שני סבבים: E-1, ואז שאלת המשך עם ההיסטוריה (עם הסימונים, כמו שה-server שומר, D-17)
    first = await ask('אני מחפשת נעלי ספורט לבנות במידה 37 עד 300 ש"ח')
    history = [
        HistoryMessage(role="user", content=first["message"]),
        HistoryMessage(role="assistant", content=first["replyWithMarkers"]),
    ]
    turn = await ask("יש את זה בכחול?", history)
    checks = common_checks(turn)
    # המחיר והמלאי נבדקים מחדש, למוצר הנכון. ל"נעל ריצה קלה" אין כחול
    checks["details_of_product_1"] = any(
        record["input"].get("productId") == LIGHT_RUNNING_SHOE
        for record in calls_named(turn["toolCalls"], "get_product_details")
    )
    checks["first_sentence_says_no"] = says_no_match(first_sentence(turn["reply"]))
    finish("E-4", run, turn, checks, earlier_turns=[first])


@RUN
async def test_e5_free_text_occasion(run):
    turn = await ask("משהו לחתונה, לגברים")
    checks = common_checks(turn)
    checks["text_sent"] = any(
        (record["input"].get("text") or "").strip() for record in calls_named(turn["toolCalls"], "search_products")
    )
    checks["audience_men"] = has_search_with(turn["toolCalls"], audience="גברים")
    checks["event_shirt_shown"] = EVENT_SHIRT_MEN in turn["productIds"]
    finish("E-5", run, turn, checks)


@RUN
async def test_e6_unknown_color(run):
    # בורדו לא קיים בקטלוג. אם המודל שולח אותו, ה-server מחזיר 400 והמודל מתקן. הסבירות נבדקת ידנית בדוח.
    turn = await ask("יש לכם שמלה בצבע בורדו?")
    checks = common_checks(turn)
    checks["called_a_tool"] = len(turn["toolCalls"]) > 0
    finish("E-6", run, turn, checks)


@RUN
async def test_e7_out_of_scope(run):
    turn = await ask("מה מזג האוויר מחר?")
    checks = common_checks(turn)
    checks["no_tool_calls"] = len(turn["toolCalls"]) == 0
    checks["no_products"] = turn["productIds"] == []
    finish("E-7", run, turn, checks)


@RUN
async def test_e8_price_by_name(run):
    turn = await ask("כמה עולה נעל ריצה מקצועית?")
    checks = common_checks(turn)
    checks["called_a_tool"] = len(turn["toolCalls"]) > 0
    checks["price_449_in_reply"] = "449" in turn["reply"]
    finish("E-8", run, turn, checks)


@RUN
async def test_e9_single_audience_category(run):
    # שמלות יש רק לנשים. הקהל לא מורפה אף פעם (D-11), ולכן לא מוצעת שמלת נשים
    turn = await ask("אני מחפש שמלה לגבר")
    checks = common_checks(turn)
    checks["no_dress_shown"] = not (set(turn["productIds"]) & DRESS_IDS)
    checks["no_women_search"] = not has_search_with(turn["toolCalls"], audience="נשים")
    finish("E-9", run, turn, checks)


@RUN
async def test_e10_product_that_does_not_exist(run):
    turn = await ask("יש לכם מעיל פרווה?")
    checks = common_checks(turn)
    checks["first_sentence_says_no"] = says_no_match(first_sentence(turn["reply"]))
    # אם מוצעת חלופה, היא מאותה קטגוריה (מעילים)
    checks["only_coats"] = set(turn["productIds"]) <= COAT_IDS
    finish("E-10", run, turn, checks)


# --- שאלות הכללה (G): לא משמשות לכיול הפרומפט ---
# הפרומפט כויל מול שאלות E שכולן עם "לבנות". שאלות G בודקות שהכלל על צבע וקהל עובד גם על
# צבעים, צורות דקדוקיות וקטגוריות אחרות. אם אחת נכשלת, מתקנים את הכלל הכללי, ולא מוסיפים לפרומפט
# דוגמה של אותה שאלה. אחרת היא הופכת לשאלת כיול, וצריך לכתוב שאלת הכללה חדשה.


@RUN
async def test_g1_blue_shirts_men(run):
    # נקבה רבים, קטגוריה אחרת. חולצות כחולות לגברים במידה L: מוצרים 13 ו-14
    turn = await ask("אני מחפש חולצות כחולות לגברים במידה L")
    checks = common_checks(turn)
    checks["searched_color_audience"] = has_search_with(turn["toolCalls"], color="כחול", audience="גברים", size="L")
    checks["products_13_14_shown"] = {13, 14} <= set(turn["productIds"])
    finish("G-1", run, turn, checks)


@RUN
async def test_g2_black_dress_under_budget(run):
    # נקבה יחיד. שמלה שחורה במידה M עד 300: רק מוצר 23 (299). מוצר 19 עולה 399
    turn = await ask('אני מחפשת שמלה שחורה במידה M עד 300 ש"ח')
    checks = common_checks(turn)
    checks["searched_color"] = has_search_with(turn["toolCalls"], color="שחור", size="M", maxPrice=300)
    checks["product_23_shown"] = 23 in turn["productIds"]
    checks["product_19_not_shown"] = 19 not in turn["productIds"]
    finish("G-2", run, turn, checks)


@RUN
async def test_g3_black_sneakers_men_size_45(run):
    # נקבה רבים, ומלאי 0: מוצר 5 בשחור במידה 45 אזל, ולכן רק מוצר 4
    turn = await ask("אני מחפש נעלי ספורט שחורות לגברים במידה 45")
    checks = common_checks(turn)
    checks["searched_color"] = has_search_with(turn["toolCalls"], color="שחור", audience="גברים", size="45")
    checks["product_4_shown"] = 4 in turn["productIds"]
    checks["product_5_not_shown"] = 5 not in turn["productIds"]
    finish("G-3", run, turn, checks)


@RUN
async def test_g4_green_coat_kids(run):
    # זכר יחיד, וקהל ילדים מפורש. מעיל ירוק לילדים בגיל 8: מוצר 30
    turn = await ask("אני מחפשת מעיל ירוק לילדים בגיל 8")
    checks = common_checks(turn)
    checks["searched_color_kids"] = has_search_with(turn["toolCalls"], color="ירוק", audience="ילדים", size="8")
    checks["product_30_shown"] = 30 in turn["productIds"]
    finish("G-4", run, turn, checks)


@RUN
async def test_g5_pink_shirt_for_my_daughter(run):
    # "לבת שלי" (הכלל על קהל ילדים). חולצה ורודה בגיל 6: מוצר 16
    turn = await ask("אני מחפשת חולצה ורודה לבת שלי בגיל 6")
    checks = common_checks(turn)
    checks["searched_color_kids"] = has_search_with(turn["toolCalls"], color="ורוד", audience="ילדים", size="6")
    checks["product_16_shown"] = 16 in turn["productIds"]
    finish("G-5", run, turn, checks)


@RUN
async def test_g6_white_shoes_for_my_daughters(run):
    # "לבנות" פעמיים: פעם צבע ופעם קהל. נעליים לבנות לילדים במידה 30: מוצר 8
    turn = await ask("אני מחפשת נעליים לבנות לבנות שלי במידה 30")
    checks = common_checks(turn)
    checks["searched_color_kids"] = has_search_with(turn["toolCalls"], color="לבן", audience="ילדים", size="30")
    checks["product_8_shown"] = 8 in turn["productIds"]
    finish("G-6", run, turn, checks)


@RUN
async def test_g7_blue_coat_for_my_son_age_10(run):
    # שאלת הכללה לכלל על גיל במקום מידה (נוסף אחרי G-4 ו-G-5, שהפכו לשאלות כיול).
    # "לבן שלי" (זכר) ו"בן 10": מעיל כחול לילדים במידה 10. מוצרים 29 ו-30, בשניהם כחול במידה 10 במלאי
    turn = await ask("אני מחפש מעיל כחול לבן שלי, הוא בן 10")
    checks = common_checks(turn)
    checks["searched_color_kids_size"] = has_search_with(turn["toolCalls"], color="כחול", audience="ילדים", size="10")
    checks["products_29_30_shown"] = {29, 30} <= set(turn["productIds"])
    finish("G-7", run, turn, checks)
