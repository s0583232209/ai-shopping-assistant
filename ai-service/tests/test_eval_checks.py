# בדיקות לפונקציות הבדיקה של סט ההערכה (evals/eval_checks.py). בלי LLM ובלי רשת, ולכן רצות עם שאר הבדיקות.
# אם הפונקציות האלה טועות, סט ההערכה ידווח על עבר או נכשל שגוי, ולכן גם הן נבדקות.

from evals.eval_checks import (
    calls_named,
    first_sentence,
    has_search_with,
    numbers_from_results,
    prices_in_text,
    relaxed_retries,
    says_no_match,
    unverified_prices,
)

SEARCH = {
    "name": "search_products",
    "input": {"category": "נעלי ספורט", "audience": "נשים", "maxPrice": 300},
    "output": {
        "matches": [],
        "alternatives": [
            {"productId": 1, "price": 279, "reason": "SIZE_NEARBY"},
            {"productId": 2, "price": 329, "reason": "PRICE_ABOVE_MAX", "overBy": 29},
        ],
    },
    "is_error": False,
}
DETAILS = {"name": "get_product_details", "input": {"productId": 1}, "output": {"productId": 1, "price": 279}, "is_error": False}
ERROR = {"name": "search_products", "input": {"color": "בורדו"}, "output": {"error": "INVALID_VALUE", "price": 999}, "is_error": True}


def test_prices_in_text_reads_all_currency_forms():
    text = 'נעל ב-279 ש"ח, אחרת ב-329 ₪, שלישית ב-₪199, רביעית ב-249 ש״ח, וחמישית ב-1,099 שקלים'
    assert prices_in_text(text) == {279, 329, 199, 249, 1099}


def test_prices_in_text_ignores_numbers_without_currency():
    assert prices_in_text("במידה 38 יש 3 צבעים") == set()


def test_prices_in_text_does_not_cross_lines():
    # רשימה ממוספרת: ה-2 של השורה הבאה אינו מחיר (באג שנמצא בהרצת G-7)
    assert prices_in_text("1. **מעיל גשם** – 199 ₪\n2. **מעיל פוך לילדים** – 249 ₪") == {199, 249}


def test_numbers_from_results_takes_price_and_over_by_and_skips_errors():
    assert numbers_from_results([SEARCH, ERROR]) == {279, 329, 29}


def test_unverified_prices_empty_when_all_prices_come_from_tools():
    reply = 'נעל ריצה קלה ב-279 ש"ח, ונעל אימון ב-329 ש"ח, 29 ש"ח מעל התקציב'
    assert unverified_prices(reply, [SEARCH], "עד 300") == set()


def test_unverified_prices_finds_invented_price():
    assert unverified_prices('נעל ריצה קלה ב-259 ש"ח', [SEARCH], "") == {259}


def test_unverified_prices_allows_the_customer_budget():
    # "לא מצאתי עד 300 ש"ח" חוזר על מה שהלקוחה כתבה, ולא על נתון מהמלאי
    assert unverified_prices('לא מצאתי עד 300 ש"ח', [], 'עד 300 ש"ח') == set()


def test_first_sentence_skips_empty_lines():
    assert first_sentence("\n\nלצערי אין בלבן. יש בוורוד.") == "לצערי אין בלבן"


def test_says_no_match():
    assert says_no_match("לצערי אין במידה 38")
    assert says_no_match("לא, הנעל הזו לא מגיעה בכחול")
    assert not says_no_match("מצאתי שלוש נעליים מתאימות")
    # "לא" בתוך מילה אחרת לא נחשב
    assert not says_no_match("הנעל מתאימה ללאה")


def test_calls_named_and_has_search_with():
    records = [SEARCH, DETAILS]
    assert calls_named(records, "get_product_details") == [DETAILS]
    assert has_search_with(records, audience="נשים", maxPrice=300)
    assert not has_search_with(records, audience="גברים")


def _search(input: dict, matches: int = 0, is_error: bool = False) -> dict:
    # רשומת חיפוש כמו ש-RecordingTools שומר אותה
    return {
        "name": "search_products",
        "input": input,
        "output": {"matches": [{"productId": 1}] * matches, "alternatives": []},
        "is_error": is_error,
    }


def test_relaxed_retries_finds_dropped_field_and_strict():
    # E-3 מההרצה השנייה: חיפוש מחמיר בלי התאמות, ואחריו חיפוש בלי strict ובלי צבע
    first = _search({"color": "לבן", "size": "38", "maxPrice": 300, "strict": ["price", "color"]})
    second = _search({"size": "38", "maxPrice": 300})
    assert sorted(relaxed_retries([first, second])) == ["dropped color", "dropped strict color", "dropped strict price"]


def test_relaxed_retries_allows_retry_after_error_or_after_matches():
    # אחרי 400 (צבע לא קיים) מותר לתקן. אחרי חיפוש עם התאמות, חיפוש נוסף אינו הרפיה
    error = _search({"color": "בורדו", "category": "שמלות"}, is_error=True)
    with_matches = _search({"category": "שמלות", "audience": "נשים"}, matches=2)
    later = _search({"category": "שמלות"})
    assert relaxed_retries([error, later]) == []
    assert relaxed_retries([with_matches, later]) == []


def test_relaxed_retries_ignores_text_limit_and_changed_values():
    first = _search({"color": "לבן", "text": "לריצה", "limit": 5})
    second = _search({"color": "שחור", "limit": 10})
    assert relaxed_retries([first, second]) == []
