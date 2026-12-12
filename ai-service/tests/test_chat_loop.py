# בדיקות הלולאה עם LLM מדומה ו-Tools מדומים: בלי רשת ובלי עלות (D-57, D-121, SPEC §5.3).

import json
import logging

import pytest

from app.chat_loop import ChatLoop, collect_product_ids
from app.config import get_settings
from app.llm_gateway import ToolCall
from app.messages import LIMIT_REACHED, LLM_INCOMPLETE, TOOL_FAILURE
from app.schemas import HistoryMessage
from app.tools_gateway import ToolResult
from tests.fakes import (
    DEFAULT_SCHEMAS,
    FakeLlm,
    FakeToolsGateway,
    stopped_response,
    text_response,
    tool_response,
)

QUESTION = 'אני מחפשת נעלי ספורט לבנות במידה 38 עד 300 ש"ח'
SEARCH_INPUT = {"category": "נעלי ספורט", "color": "לבן", "size": "38", "maxPrice": 300}
SEARCH_RESULT = ToolResult(content={"matches": [{"productId": 12, "name": "Cloud Runner"}]}, is_error=False)


def make_loop(
    scripted: list, results: dict | None = None, fail_on: str | None = None
) -> tuple[ChatLoop, FakeLlm, FakeToolsGateway]:
    llm = FakeLlm(scripted)
    tools = FakeToolsGateway(results or {"search_products": SEARCH_RESULT}, fail_on=fail_on)
    return ChatLoop(llm, tools, get_settings()), llm, tools


@pytest.mark.anyio
async def test_answer_without_tool():
    loop, llm, tools = make_loop([text_response("אני עוזר לקניות בחנות.")])

    result = await loop.run([], "מי אתה?")

    assert result.reply == "אני עוזר לקניות בחנות."
    assert result.outcome == "ok"
    assert len(llm.calls) == 1
    assert tools.calls == []


@pytest.mark.anyio
async def test_first_call_has_system_schemas_and_conversation():
    loop, llm, _ = make_loop([text_response("כן")])
    history = [
        HistoryMessage(role="user", content="יש נעליים?"),
        HistoryMessage(role="assistant", content="כן, יש."),
    ]

    await loop.run(history, "במידה 38?")

    first = llm.calls[0]
    # הערכים החוקיים בסוף פרומפט המערכת (D-09), והסכמות כמו שהגיעו מה-server (D-12)
    assert first["system"].endswith("sizes: 38")
    assert first["tools"] == DEFAULT_SCHEMAS
    assert first["messages"] == [
        {"role": "user", "content": "יש נעליים?"},
        {"role": "assistant", "content": "כן, יש."},
        {"role": "user", "content": "במידה 38?"},
    ]


@pytest.mark.anyio
async def test_facets_are_fetched_on_every_request():
    loop, _, tools = make_loop([text_response("א"), text_response("ב")])

    await loop.run([], "שאלה 1")
    await loop.run([], "שאלה 2")

    assert tools.facets_requests == 2


@pytest.mark.anyio
async def test_one_tool_round_then_answer():
    call = ToolCall(id="toolu_01", name="search_products", input=SEARCH_INPUT)
    loop, llm, tools = make_loop([tool_response(call), text_response("מצאתי את Cloud Runner [P12].")])

    result = await loop.run([], QUESTION)

    # ה-Tool הופעל עם הקלט של המודל, והמודל נקרא פעם שנייה עם התוצאה
    assert tools.calls == [("search_products", SEARCH_INPUT)]
    assert len(llm.calls) == 2
    tool_message = llm.calls[1]["messages"][-1]
    assert tool_message == {
        "role": "user",
        "content": [
            {
                "type": "tool_result",
                "tool_use_id": "toolu_01",
                "content": json.dumps(SEARCH_RESULT.content, ensure_ascii=False),
                "is_error": False,
            }
        ],
    }
    # מוצר 12 הגיע מה-Tool: הלקוח מקבל טקסט נקי, וההיסטוריה שומרת את הסימון (D-15)
    assert result.reply == "מצאתי את Cloud Runner."
    assert result.reply_with_markers == "מצאתי את Cloud Runner [P12]."
    assert result.product_ids == [12]
    assert result.outcome == "ok"


@pytest.mark.anyio
async def test_raw_content_is_sent_back_unchanged():
    first = tool_response(ToolCall(id="toolu_01", name="search_products", input={}))
    loop, llm, _ = make_loop([first, text_response("סיום")])

    await loop.run([], QUESTION)

    assistant_message = llm.calls[1]["messages"][-2]
    assert assistant_message["role"] == "assistant"
    # אותו אובייקט בדיוק, בלי העתקה ובלי סינון (D-57)
    assert assistant_message["content"] is first.raw_content


@pytest.mark.anyio
async def test_tool_400_goes_back_to_model_as_error_and_loop_continues():
    error = ToolResult(content={"title": "Invalid value", "detail": "color 'ורוד' is not valid"}, is_error=True)
    loop, llm, _ = make_loop(
        [
            tool_response(ToolCall(id="toolu_01", name="search_products", input={"color": "ורוד"})),
            text_response("אין צבע כזה בחנות."),
        ],
        results={"search_products": error},
    )

    result = await loop.run([], "נעליים ורודות")

    block = llm.calls[1]["messages"][-1]["content"][0]
    assert block["is_error"] is True
    assert "ורוד" in block["content"]
    assert result.outcome == "ok"
    assert result.reply == "אין צבע כזה בחנות."


@pytest.mark.anyio
async def test_two_tools_in_one_round_return_in_one_user_message():
    details = ToolResult(content={"productId": 12, "price": 279}, is_error=False)
    calls = [
        ToolCall(id="toolu_01", name="search_products", input={"color": "לבן"}),
        ToolCall(id="toolu_02", name="get_product_details", input={"productId": 12}),
    ]
    loop, llm, tools = make_loop(
        [tool_response(*calls), text_response("סיום")],
        results={"search_products": SEARCH_RESULT, "get_product_details": details},
    )

    await loop.run([], QUESTION)

    # הופעלו לפי הסדר
    assert [name for name, _ in tools.calls] == ["search_products", "get_product_details"]
    # הודעת user אחת עם שתי התוצאות, באותו סדר
    second_call_messages = llm.calls[1]["messages"]
    assert [m["role"] for m in second_call_messages] == ["user", "assistant", "user"]
    blocks = second_call_messages[-1]["content"]
    assert [b["tool_use_id"] for b in blocks] == ["toolu_01", "toolu_02"]


@pytest.mark.anyio
async def test_five_tool_calls_pass_and_sixth_returns_limit_reached():
    # חמישה סבבים עם Tool אחד, ואז בקשה שישית
    rounds = [
        tool_response(ToolCall(id=f"toolu_{i}", name="search_products", input={})) for i in range(6)
    ]
    loop, llm, tools = make_loop(rounds)

    result = await loop.run([], QUESTION)

    assert len(tools.calls) == 5  # השישית לא הופעלה
    assert len(llm.calls) == 6
    assert result.outcome == "limit_reached"
    assert result.reply == LIMIT_REACHED
    assert result.reply_with_markers == LIMIT_REACHED
    assert result.product_ids == []


@pytest.mark.anyio
async def test_limit_counts_each_tool_in_a_round():
    # שלושה סבבים עם שני Tools: הקריאה השישית היא השנייה בסבב השלישי
    def two_calls(round_number: int):
        return tool_response(
            ToolCall(id=f"toolu_{round_number}a", name="search_products", input={}),
            ToolCall(id=f"toolu_{round_number}b", name="search_products", input={}),
        )

    loop, llm, tools = make_loop([two_calls(1), two_calls(2), two_calls(3)])

    result = await loop.run([], QUESTION)

    assert len(tools.calls) == 5
    assert len(llm.calls) == 3
    assert result.outcome == "limit_reached"


@pytest.mark.anyio
async def test_summary_is_logged_with_tokens_cost_and_outcome(caplog):
    call = ToolCall(id="toolu_01", name="search_products", input={})
    loop, _, _ = make_loop([tool_response(call), text_response("סיום")])

    with caplog.at_level(logging.INFO, logger="ai_service.chat"):
        await loop.run([], QUESTION)

    summary = next(r for r in caplog.records if r.getMessage() == "chat summary")
    # שני סבבים של 100 טוקני קלט ו-10 טוקני פלט (USAGE ב-fakes.py)
    assert summary.outcome == "ok"
    assert summary.toolCalls == 1
    assert summary.inputTokens == 200
    assert summary.outputTokens == 20
    assert summary.costUsd == pytest.approx((200 * 0.10 + 20 * 0.50) / 1_000_000)


# --- מסלולי הכשל (כרטיס 2.3, D-13, D-55) ---


def assert_fixed(result, text: str, outcome: str) -> None:
    # הודעה קבועה מהקוד: אותו טקסט בשני השדות, ובלי מוצרים
    assert result.outcome == outcome
    assert result.reply == text
    assert result.reply_with_markers == text
    assert result.product_ids == []


@pytest.mark.anyio
async def test_tool_system_error_returns_tool_failure_without_calling_model_again():
    # AC-8: ה-Tool נכשל (5xx או timeout), והמודל לא רואה את התקלה
    call = ToolCall(id="toolu_01", name="search_products", input=SEARCH_INPUT)
    loop, llm, tools = make_loop([tool_response(call), text_response("לא אמור להגיע")], fail_on="call")

    result = await loop.run([], QUESTION)

    assert_fixed(result, TOOL_FAILURE, "tool_failure")
    assert len(llm.calls) == 1
    assert len(tools.calls) == 1


@pytest.mark.anyio
@pytest.mark.parametrize("fail_on", ["facets", "schemas"])
async def test_failure_before_model_returns_tool_failure_and_model_is_not_called(fail_on):
    loop, llm, _ = make_loop([text_response("לא אמור להגיע")], fail_on=fail_on)

    result = await loop.run([], QUESTION)

    assert_fixed(result, TOOL_FAILURE, "tool_failure")
    assert llm.calls == []


@pytest.mark.anyio
@pytest.mark.parametrize("stop_reason", ["max_tokens", "refusal"])
async def test_incomplete_stop_returns_llm_incomplete(stop_reason):
    # AC-14: הלקוח לא מקבל חצי משפט, וה-Tool שבתשובה הקטועה לא מופעל
    loop, llm, tools = make_loop([stopped_response(stop_reason)])

    result = await loop.run([], QUESTION)

    assert_fixed(result, LLM_INCOMPLETE, "llm_incomplete")
    assert len(llm.calls) == 1
    assert tools.calls == []


@pytest.mark.anyio
async def test_incomplete_stop_after_a_tool_round_returns_llm_incomplete():
    call = ToolCall(id="toolu_01", name="search_products", input=SEARCH_INPUT)
    loop, llm, tools = make_loop([tool_response(call), stopped_response("max_tokens")])

    result = await loop.run([], QUESTION)

    assert_fixed(result, LLM_INCOMPLETE, "llm_incomplete")
    assert len(llm.calls) == 2
    assert len(tools.calls) == 1


@pytest.mark.anyio
async def test_tool_failure_is_logged_in_summary(caplog):
    call = ToolCall(id="toolu_01", name="search_products", input={})
    loop, _, _ = make_loop([tool_response(call)], fail_on="call")

    with caplog.at_level(logging.INFO, logger="ai_service.chat"):
        await loop.run([], QUESTION)

    summary = next(r for r in caplog.records if r.getMessage() == "chat summary")
    assert summary.outcome == "tool_failure"
    assert summary.toolCalls == 1
    assert summary.inputTokens == 100


# ---------- סימוני מוצרים (כרטיס 2.4, D-15) ----------


def test_collect_product_ids_from_matches():
    content = {"matches": [{"productId": 12, "name": "Cloud Runner"}, {"productId": 17, "name": "Street Pro"}]}

    assert collect_product_ids(content) == {12, 17}


def test_collect_product_ids_from_alternatives():
    # אין התאמות, רק חלופות. אותו מוצר יכול להופיע בשני סוגי חלופות
    content = {
        "matches": [],
        "alternatives": [
            {"productId": 12, "reason": "SIZE_NEARBY"},
            {"productId": 12, "reason": "OTHER_COLOR"},
            {"productId": 17, "reason": "PRICE_ABOVE_MAX"},
        ],
    }

    assert collect_product_ids(content) == {12, 17}


def test_collect_product_ids_from_product_details():
    # get_product_details מחזיר מוצר אחד, עם productId ברמה העליונה
    content = {"productId": 12, "name": "Cloud Runner", "variants": []}

    assert collect_product_ids(content) == {12}


def test_collect_product_ids_from_result_without_products():
    assert collect_product_ids({"matches": []}) == set()


@pytest.mark.anyio
async def test_invented_id_does_not_reach_product_ids():
    # ה-Tool החזיר רק את מוצר 12, אבל המודל כתב גם [P99]
    call = ToolCall(id="toolu_01", name="search_products", input=SEARCH_INPUT)
    loop, _, _ = make_loop([tool_response(call), text_response("Cloud Runner [P12] או Ghost [P99].")])

    result = await loop.run([], QUESTION)

    assert result.product_ids == [12]
    assert result.reply == "Cloud Runner או Ghost."
    assert result.reply_with_markers == "Cloud Runner [P12] או Ghost."


@pytest.mark.anyio
async def test_ids_from_two_rounds_are_both_allowed():
    # סבב ראשון: חיפוש (מוצר 12). סבב שני: פרטי מוצר 17. שניהם תקינים בתשובה הסופית
    details = ToolResult(content={"productId": 17, "name": "Street Pro"}, is_error=False)
    loop, _, _ = make_loop(
        [
            tool_response(ToolCall(id="toolu_01", name="search_products", input=SEARCH_INPUT)),
            tool_response(ToolCall(id="toolu_02", name="get_product_details", input={"productId": 17})),
            text_response("Cloud Runner [P12] ו-Street Pro [P17]"),
        ],
        results={"search_products": SEARCH_RESULT, "get_product_details": details},
    )

    result = await loop.run([], QUESTION)

    assert result.product_ids == [12, 17]


@pytest.mark.anyio
async def test_id_from_history_is_not_allowed_without_a_tool_call():
    # מוצר 12 הוזכר בתשובה קודמת, אבל בשאלה הזו לא נקרא אף Tool:
    # המחיר והמלאי שלו לא נבדקו עכשיו, ולכן אין כרטיס (D-15)
    history = [
        HistoryMessage(role="user", content="נעלי ספורט"),
        HistoryMessage(role="assistant", content="יש את Cloud Runner [P12]."),
    ]
    loop, _, _ = make_loop([text_response("כן, Cloud Runner [P12] קלה מאוד.")])

    result = await loop.run(history, "היא קלה?")

    assert result.product_ids == []
    assert result.reply == "כן, Cloud Runner קלה מאוד."


@pytest.mark.anyio
async def test_history_with_markers_is_sent_to_model_unchanged():
    # הסימונים בהיסטוריה הם מה שמאפשר למודל להבין "את זה" (D-17)
    history = [
        HistoryMessage(role="user", content="נעלי ספורט"),
        HistoryMessage(role="assistant", content="יש את Cloud Runner [P12]."),
    ]
    loop, llm, _ = make_loop([text_response("כן")])

    await loop.run(history, "יש את זה בכחול?")

    assert llm.calls[0]["messages"][1] == {"role": "assistant", "content": "יש את Cloud Runner [P12]."}


@pytest.mark.anyio
async def test_error_result_does_not_add_ids():
    # תוצאת 400 לא נחשבת מקור למזהים, גם אם יש בה שדה productId
    error = ToolResult(content={"error": "NOT_FOUND", "field": "productId", "productId": 99}, is_error=True)
    loop, _, _ = make_loop(
        [
            tool_response(ToolCall(id="toolu_01", name="get_product_details", input={"productId": 99})),
            text_response("מוצר [P99] לא נמצא."),
        ],
        results={"get_product_details": error},
    )

    result = await loop.run([], "מה עם מוצר 99?")

    assert result.product_ids == []
    assert result.reply == "מוצר לא נמצא."
