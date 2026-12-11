# ההגדרות של ai-service, נקראות ממשתני סביבה (D-56, SPEC §5.1, §8).
# כל ערך טכני (מודל, גבולות, זמנים, מחירים) נמצא כאן ולא בקוד, כדי שאפשר יהיה לשנות אותו בלי שינוי קוד (D-02, D-14).
#
# איך זה עובד: כש-Settings() נוצר, ‏BaseSettings קורא כל שדה ממשתנה הסביבה שכתוב ב-validation_alias שלו.
#   llm_model  <--  LLM_MODEL       אם המשתנה מוגדר, הערך שלו נכנס לשדה, ומומר לסוג (למשל "5" ל-int)
#                                   אם הוא לא מוגדר, נכנס ה-default
#   backend_url <-- BACKEND_URL     אין default: אם המשתנה חסר, יצירת Settings נכשלת והשירות לא עולה
#
# (אופציונלי) בלי validation_alias, ‏BaseSettings היה מחפש את המשתנה לפי שם השדה עצמו, בלי תלות באותיות
# גדולות, והתוצאה הייתה זהה. השם כתוב כאן במפורש כדי שיהיה ברור מאיפה כל ערך מגיע (D-123).

from functools import lru_cache

from pydantic import Field, SecretStr
from pydantic_settings import BaseSettings


class Settings(BaseSettings):
    # --- סודות וכתובות: בלי default, ולכן חובה ---
    # SecretStr מוצג כ-********** בכל הדפסה, ולכן לא דולף ללוג בטעות (D-53).
    internal_api_key: SecretStr = Field(validation_alias="INTERNAL_API_KEY")
    anthropic_api_key: SecretStr = Field(validation_alias="ANTHROPIC_API_KEY")
    # הכתובת של ה-server, למשל http://server:8080 ב-compose (D-122)
    backend_url: str = Field(validation_alias="BACKEND_URL")

    # --- ה-LLM (D-02, D-56) ---
    # "anthropic" הוא הספק היחיד היום. create_gateway() בוחר לפיו את המימוש.
    llm_provider: str = Field(default="anthropic", validation_alias="LLM_PROVIDER")
    # החלפת מודל: LLM_MODEL=claude-sonnet-5-5, יחד עם המחירים שלו למטה
    llm_model: str = Field(default="claude-haiku-5-5", validation_alias="LLM_MODEL")
    # החשיבה של Haiku 5.5 נספרת בתוך המגבלה, ולכן 4096 ולא 1024 (D-56)
    llm_max_tokens: int = Field(default=4096, validation_alias="LLM_MAX_TOKENS")
    # low / medium / high. ‏medium היא ברירת המחדל של Haiku 5.5. ‏low יימדד בכרטיס 2.5
    llm_effort: str = Field(default="medium", validation_alias="LLM_EFFORT")
    # ברירת המחדל של ה-SDK היא 10 דקות, ארוך מדי לצ'אט.
    # יחד עם ניסיון חוזר אחד, סבב אחד מגיע לכ-40 שניות לכל היותר, פחות מ-60 השניות של ה-server (D-108, D-127).
    llm_timeout_seconds: float = Field(default=20, validation_alias="LLM_TIMEOUT_SECONDS")
    # כמה פעמים ה-SDK מנסה שוב אחרי כשל רגעי (429, ‏5xx, רשת). ברירת המחדל של ה-SDK היא 2 (D-127).
    llm_max_retries: int = Field(default=1, validation_alias="LLM_MAX_RETRIES")
    # דולרים למיליון טוקנים, רק להערכת העלות בלוג
    llm_input_price_per_mtok: float = Field(
        default=0.10, validation_alias="LLM_INPUT_PRICE_PER_MTOK"
    )
    llm_output_price_per_mtok: float = Field(
        default=0.50, validation_alias="LLM_OUTPUT_PRICE_PER_MTOK"
    )

    # --- הלולאה וה-Tools (D-14, D-57) ---
    # הקריאה השישית ל-Tool מחזירה limit_reached (D-121)
    max_tool_calls: int = Field(default=5, validation_alias="MAX_TOOL_CALLS")
    # לכל קריאה ל-server: הסכמות, ה-facets וכל Tool
    tool_timeout_seconds: float = Field(default=5, validation_alias="TOOL_TIMEOUT_SECONDS")

    log_level: str = Field(default="INFO", validation_alias="LOG_LEVEL")


@lru_cache
def get_settings() -> Settings:
    # נוצר פעם אחת, בעליית השירות, ומשותף לכל הבקשות.
    # מופיע גם כ-Depends, כדי שאפשר יהיה להחליף אותו בבדיקות.
    return Settings()
