# סימוני המוצרים בתשובת המודל: המודל כותב [P12] אחרי שם של מוצר, והקובץ הזה מחליט מה נשאר (D-15, D-17, SPEC §5.5).
# מזהה נחשב תקין רק אם הוא הופיע בתוצאת Tool באותה שאלה. כך המודל לא יכול "להמציא" כרטיס (AC-9).

import re
from dataclasses import dataclass

# סימון אחד: [P ואחריו ספרות ו-]. ‏\s* בהתחלה תופס גם את הרווח שלפני הסימון,
# כדי ש-"Cloud Runner [P12]." יהפוך ל-"Cloud Runner." ולא ל-"Cloud Runner ." (רווח מיותר לפני הנקודה).
# הסוגריים העגולים סביב \d+ הם "קבוצה": דרכם שולפים את המספר עצמו (group(1)).
# "[P 12]", עם רווח, לא מתאים לתבנית ונשאר בטקסט כמו שהוא. זה מכוון: רק פורמט מדויק נחשב סימון.
MARKER = re.compile(r"\s*\[P(\d+)\]")


@dataclass
class MarkerResult:
    # המזהים התקינים, בלי כפילויות, לפי סדר ההופעה בטקסט. מהם ה-server בונה כרטיסים.
    product_ids: list[int]
    # הטקסט בלי שום סימון. זה מה שהלקוח רואה.
    clean_text: str
    # הטקסט עם הסימונים התקינים בלבד. זה מה שנשמר בהיסטוריה, כדי ש"את זה" בשאלת המשך יובן.
    marked_text: str


def extract_products(text: str, allowed_ids: set[int]) -> MarkerResult:
    product_ids: list[int] = []

    def keep_if_allowed(match: re.Match) -> str:
        # נקראת פעם אחת לכל סימון שנמצא. מה שהיא מחזירה מחליף את הסימון בטקסט.
        product_id = int(match.group(1))
        if product_id not in allowed_ids:
            # מזהה שלא הגיע מ-Tool: מוחקים אותו, כולל הרווח שלפניו
            return ""
        if product_id not in product_ids:
            # אותו מוצר שמוזכר פעמיים מקבל כרטיס אחד
            product_ids.append(product_id)
        # מזהה תקין: משאירים את הסימון בדיוק כמו שהיה
        return match.group(0)

    marked_text = MARKER.sub(keep_if_allowed, text)
    # מהטקסט שכבר סונן מוחקים את כל הסימונים שנשארו, וכך מתקבל הטקסט שהלקוח רואה
    clean_text = MARKER.sub("", marked_text)
    return MarkerResult(product_ids=product_ids, clean_text=clean_text, marked_text=marked_text)
