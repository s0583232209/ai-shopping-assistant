# הגדרת הלוגים של ai-service (D-47, D-53): שורת JSON אחת לכל אירוע, ל-stdout.
# כל שורה כוללת את מזהה הבקשה, וערכי סודות מוחלפים ב-*** לפני הכתיבה.

import logging
import sys
from contextvars import ContextVar
from typing import Any, TextIO

from pythonjsonlogger.json import JsonFormatter

from app.config import Settings

# מזהה הבקשה הנוכחית. ContextVar שומר ערך נפרד לכל בקשה, גם כשכמה בקשות רצות במקביל.
# ה-middleware ב-main.py קובע אותו, ו-RequestIdFilter מוסיף אותו לכל שורה.
request_id_var: ContextVar[str] = ContextVar("request_id", default="-")

REDACTED = "***"

# כותרות שהערך שלהן תמיד סודי, גם אם הוא לא מופיע ברשימת הסודות (D-53)
SENSITIVE_HEADERS = {"x-internal-key", "x-api-key", "authorization"}

# השדות שכל LogRecord מכיל. כל שדה אחר הגיע מ-extra={...}, ואותו צריך לבדוק.
_STANDARD_RECORD_FIELDS = set(
    logging.LogRecord("", logging.INFO, "", 0, "", None, None).__dict__
) | {"message", "asctime"}


class RequestIdFilter(logging.Filter):
    def filter(self, record: logging.LogRecord) -> bool:
        record.requestId = request_id_var.get()
        return True


class SecretRedactingFilter(logging.Filter):
    """מחליף ב-*** כל מופע של ערך סודי, בהודעה ובכל שדה שנוסף ב-extra."""

    def __init__(self, secret_values: list[str]):
        super().__init__()
        # מחרוזת ריקה הייתה "נמצאת" בכל מקום, ולכן מסננים אותה
        self._secret_values = [value for value in secret_values if value]

    def filter(self, record: logging.LogRecord) -> bool:
        # מרכיבים את ההודעה הסופית (msg % args) ואז מנקים אותה
        record.msg = self._redact(record.getMessage())
        record.args = None
        for field, value in list(record.__dict__.items()):
            if field not in _STANDARD_RECORD_FIELDS:
                setattr(record, field, self._redact(value))
        return True

    def _redact(self, value: Any) -> Any:
        # עובר על מחרוזות, מילונים ורשימות, גם כשהם מקוננים (למשל גוף JSON או כותרות)
        if isinstance(value, str):
            for secret in self._secret_values:
                value = value.replace(secret, REDACTED)
            return value
        if isinstance(value, dict):
            return {
                key: REDACTED
                if isinstance(key, str) and key.lower() in SENSITIVE_HEADERS
                else self._redact(item)
                for key, item in value.items()
            }
        if isinstance(value, list):
            return [self._redact(item) for item in value]
        return value


def configure_logging(settings: Settings, stream: TextIO | None = None) -> None:
  
    handler = logging.StreamHandler(stream or sys.stdout)
    handler.setFormatter(
        JsonFormatter(
            "{asctime}{levelname}{name}{message}",
            style="{",
            rename_fields={"asctime": "time", "levelname": "level", "name": "logger"},
            # עברית נכתבת כמו שהיא, ולא כ-ש..., כדי שהלוג יהיה קריא
            json_ensure_ascii=False,
        )
    )
    handler.addFilter(RequestIdFilter())
    # כל ערך סודי שה-filter מחפש ומחליף ב-*** בכל שורת לוג (D-53)
    handler.addFilter(
        SecretRedactingFilter(
            [
                settings.internal_api_key.get_secret_value(),
                settings.anthropic_api_key.get_secret_value(),
            ]
        )
    )

    root = logging.getLogger()
    root.handlers = [handler]
    root.setLevel(settings.log_level.upper())

    # uvicorn מגדיר handlers משלו, בטקסט רגיל. מפנים את ההודעות שלו ל-root, כדי שגם הן יהיו JSON.
    for name in ("uvicorn", "uvicorn.error"):
        uvicorn_logger = logging.getLogger(name)
        uvicorn_logger.handlers = []
        uvicorn_logger.propagate = True
    # שורת הגישה של uvicorn מיותרת: ה-middleware כבר רושם כל בקשה, עם יותר פרטים
    logging.getLogger("uvicorn.access").disabled = True
