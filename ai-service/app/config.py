# ההגדרות של ai-service, נקראות ממשתני סביבה (D-56, SPEC §5.1).
# בכרטיס 1.7א רק מה שהשלד צריך. שאר השדות מ-SPEC §8 נוספים בכרטיס 2.2, כשיש בהם שימוש.

from functools import lru_cache

from pydantic import SecretStr
from pydantic_settings import BaseSettings


class Settings(BaseSettings):
    # SecretStr מוצג כ-********** בכל הדפסה, ולכן לא דולף ללוג בטעות (D-53).
    # אין ברירת מחדל: אם המשתנה חסר, יצירת Settings נכשלת והשירות לא עולה.
    internal_api_key: SecretStr
    log_level: str = "INFO"


@lru_cache
def get_settings() -> Settings:
    # נוצר פעם אחת, בעליית השירות, ומשותף לכל הבקשות.
    # מופיע גם כ-Depends, כדי שאפשר יהיה להחליף אותו בבדיקות.
    return Settings()
