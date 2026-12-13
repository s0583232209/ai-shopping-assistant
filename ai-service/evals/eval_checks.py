# פונקציות הבדיקה של סט ההערכה (כרטיס 2.5). בלי רשת ובלי LLM, ולכן נבדקות בחינם ב-tests/test_eval_checks.py.
# הן מקבלות את מה שנרשם בזמן ההרצה (הקריאות ל-Tools והתשובה), ומחזירות True או False לכל בדיקה.

import re

# מספר שצמוד לסימן מטבע: "279 ש"ח", "279 ₪", "₪279", "279 שקלים". גם עם גרשיים עבריים (ש״ח).
# מספרים בלי מטבע (מידה 38, "3 צבעים") לא נחשבים מחיר.
# בין המספר למטבע מותר רק רווח או טאב, לא ירידת שורה: אחרת "199 ₪\n2. מעיל" נקרא כמחיר 2.
_NUMBER = r"(\d[\d,]*(?:\.\d+)?)"
_CURRENCY = r"(?:₪|ש\"ח|ש״ח|שקלים|שקל|ש'ח)"
_PRICE_AFTER = re.compile(_NUMBER + r"[ \t]*" + _CURRENCY)
_PRICE_BEFORE = re.compile(r"₪[ \t]*" + _NUMBER)

# ניסוחים שאומרים "אין התאמה". היוריסטיקה: הדוח נקרא גם ידנית, וזו רק סינון ראשון.
_NO_MATCH_WORDS = ("אין", "לא מצאתי", "לא נמצא", "אזל", "אזלה", "לא זמין", "לא זמינה", "לצערי", "לא קיים")
# "לא" כמילה שלמה: "לא, הנעל הזו לא מגיעה בכחול"
_NO_WORD = re.compile(r"(?<![֐-׿])לא(?![֐-׿])")


def _to_number(raw: str) -> float:
    return float(raw.replace(",", ""))


def prices_in_text(text: str) -> set[float]:
    """כל המספרים בטקסט שמופיעים ליד סימן מטבע."""
    found = {_to_number(m) for m in _PRICE_AFTER.findall(text)}
    found |= {_to_number(m) for m in _PRICE_BEFORE.findall(text)}
    return found


def numbers_from_results(tool_records: list[dict]) -> set[float]:
    """המחירים שהגיעו מה-Tools: כל שדה price, וגם overBy (כמה מעל התקציב), בכל עומק של התוצאה."""
    found: set[float] = set()

    def walk(value):
        if isinstance(value, dict):
            for key, inner in value.items():
                if key in ("price", "overBy") and isinstance(inner, (int, float)):
                    found.add(float(inner))
                else:
                    walk(inner)
        elif isinstance(value, list):
            for inner in value:
                walk(inner)

    for record in tool_records:
        if not record["is_error"]:
            walk(record["output"])
    return found


def unverified_prices(reply: str, tool_records: list[dict], customer_text: str) -> set[float]:
    """AC-3: מחירים בתשובה שלא הגיעו מתוצאות ה-Tools של אותה שאלה. ריק פירושו שהבדיקה עברה.

    מספר שהלקוח עצמו כתב בשיחה (למשל התקציב "עד 300 ש"ח", גם משאלה קודמת) מותר לחזור עליו, כי הוא לא נתון מהמלאי.
    """
    allowed = numbers_from_results(tool_records)
    allowed |= {_to_number(m) for m in re.findall(_NUMBER, customer_text)}
    return prices_in_text(reply) - allowed


def first_sentence(text: str) -> str:
    """המשפט הראשון שאינו ריק: עד נקודה, סימן שאלה, סימן קריאה או שורה חדשה."""
    for part in re.split(r"[.!?\n]", text):
        if part.strip():
            return part.strip()
    return ""


def says_no_match(sentence: str) -> bool:
    """האם המשפט אומר שאין התאמה."""
    return any(word in sentence for word in _NO_MATCH_WORDS) or bool(_NO_WORD.search(sentence))


def calls_named(tool_records: list[dict], name: str) -> list[dict]:
    """רק הקריאות ל-Tool מסוים, לפי הסדר."""
    return [record for record in tool_records if record["name"] == name]


def has_search_with(tool_records: list[dict], **expected) -> bool:
    """האם הייתה קריאה ל-search_products שכל השדות שבה שווים לערכים שביקשנו (שדות נוספים מותרים)."""
    for record in calls_named(tool_records, "search_products"):
        if all(record["input"].get(key) == value for key, value in expected.items()):
            return True
    return False


# השדות שהם אילוצים של הלקוח. text ו-limit לא נחשבים: שינוי שלהם לא מרפה שום תנאי.
CONSTRAINT_FIELDS = ("category", "audience", "size", "color", "maxPrice")


def relaxed_retries(tool_records: list[dict]) -> list[str]:
    """חיפושים חוזרים שהורידו אילוץ אחרי חיפוש בלי התאמות. רשימה ריקה פירושה שהבדיקה עברה.

    הכלל בפרומפט: אחרי חיפוש בלי התאמות, החלופות שחזרו הן התשובה, ולא מחפשים שוב עם פחות אילוצים.
    נבדק מול כל חיפוש קודם שהצליח (לא 400) והחזיר 0 התאמות. אילוץ "ירד" אם השדה היה בחיפוש הקודם
    וחסר בחיפוש המאוחר, או אם ערך שהיה ב-strict חסר ב-strict המאוחר. שינוי ערך (לבן לשחור) לא נספר.
    """
    searches = calls_named(tool_records, "search_products")
    found: list[str] = []
    for index, earlier in enumerate(searches):
        if earlier["is_error"] or earlier["output"].get("matches"):
            continue
        earlier_strict = set(earlier["input"].get("strict") or [])
        for later in searches[index + 1 :]:
            for field in CONSTRAINT_FIELDS:
                if field in earlier["input"] and field not in later["input"]:
                    found.append(f"dropped {field}")
            for value in earlier_strict - set(later["input"].get("strict") or []):
                found.append(f"dropped strict {value}")
    return found
