# בדיקת המפתח הפנימי בין ה-server ל-ai-service (D-19). רק מי שמחזיק במפתח יכול לקרוא ל-/chat.

import hmac
from typing import Annotated

from fastapi import Depends, Header, HTTPException

from app.config import Settings, get_settings


async def require_internal_key(
    settings: Annotated[Settings, Depends(get_settings)],
    # FastAPI ממיר את השם x_internal_key לכותרת X-Internal-Key
    x_internal_key: Annotated[str | None, Header()] = None,
) -> None:
    expected = settings.internal_api_key.get_secret_value()
    # compare_digest משווה בזמן קבוע, כדי שמשך הבדיקה לא יסגיר כמה תווים נכונים.
    # ההשוואה על bytes, כי על str היא נכשלת בתווים שאינם ASCII.
    if x_internal_key is None or not hmac.compare_digest(
        x_internal_key.encode("utf-8"), expected.encode("utf-8")
    ):
        raise HTTPException(status_code=401, detail="Invalid internal key")
