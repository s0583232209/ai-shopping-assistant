# השער של ai-service ל-/tools/* של ה-server (D-12, D-13, D-14, D-52, D-62, SPEC §5.6).
# כאן ממפים תשובת HTTP לשלוש תוצאות: הצלחה, שגיאה שהמודל יכול לתקן (400), ותקלת מערכת (ToolSystemError).

import logging
import time
from dataclasses import dataclass
from urllib.parse import quote

import httpx2

from app.config import Settings
from app.log_setup import request_id_var
from app.tls import create_ssl_context

logger = logging.getLogger("ai_service.tools")


@dataclass
class ToolResult:
    # גוף התשובה של ה-server, כמו שהוא. חוזר למודל כ-tool_result.
    content: dict
    # True רק ב-400: הקלט של המודל לא תקין, והוא יקבל את השגיאה כדי לתקן (D-13)
    is_error: bool


class ToolSystemError(Exception):
    """תקלה שהמודל לא יכול לתקן: 401,404, 5xx,timeout, שגיאת רשת, או גוף שאינו JSON (D-13)."""


class ToolsGateway:
    def __init__(self, settings: Settings, http: httpx2.AsyncClient | None = None):
        self._internal_key = settings.internal_api_key
        # בבדיקות מעבירים לקוח עם MockTransport, ואז אין רשת בכלל.
        # אחרת נוצר לקוח אמיתי. ה-timeout חל על כל קריאה: סכמות, facets ו-Tools (D-57).
        self._http = http or httpx2.AsyncClient(
            base_url=settings.backend_url,
            timeout=settings.tool_timeout_seconds,
            # בדיקת התעודות של החיבור (בענן ה-server נמצא ב-https). ‏tls.py מסביר את ההגדרות (D-124).
            verify=create_ssl_context(),
        )
        # המצב היחיד שנשמר בין בקשות (D-12): הסכמות לא משתנות בזמן שהשירות רץ.
        # None פירושו "עוד לא נשלפו בהצלחה".
        self._schemas: list[dict] | None = None

    async def get_schemas(self) -> list[dict]:
        # נשמר רק אחרי הצלחה. אם הקריאה נכשלה, ננסה שוב בבקשה הבאה.
        if self._schemas is None:
            response = await self._send("GET", "/tools/schema")
            self._schemas = self._require_ok(response)["tools"]
        return self._schemas

    async def get_facets(self) -> dict:
        # בכל בקשה, כי הערכים החוקיים תלויים במלאי (D-09)
        response = await self._send("GET", "/tools/facets")
        return self._require_ok(response)

    async def call(self, name: str, input: dict) -> ToolResult:
        # השם מגיע מהמודל, ולכן מקודד: שם כמו "../api/chat" לא יכול להגיע לנתיב אחר ב-server.
        # שם לא מוכר מגיע ל-server כ-/tools/<שם>, ומחזיר 404, כלומר תקלת מערכת.
        response = await self._send("POST", f"/tools/{quote(name, safe='')}", input)
        if response.status_code == 200:
            return ToolResult(content=self._json(response), is_error=False)
        if response.status_code == 400:
            return ToolResult(content=self._json(response), is_error=True)
        raise ToolSystemError(f"tool {name} returned status {response.status_code}")

    async def aclose(self) -> None:
        # סוגר את החיבורים הפתוחים. נקרא בכיבוי השירות (main.py).
        await self._http.aclose()

    async def _send(self, method: str, path: str, body: dict | None = None) -> httpx2.Response:
        # המקום היחיד ששולח בקשה ל-server: הכותרות, הלוג ותרגום שגיאות רשת.
        headers = {
            "X-Internal-Key": self._internal_key.get_secret_value(),
            # אותו מזהה בקשה שהגיע מה-server, כדי לחבר את הלוגים של שתי השכבות (D-47)
            "X-Request-Id": request_id_var.get(),
        }
        started = time.perf_counter()
        try:
            response = await self._http.request(method, path, json=body, headers=headers)
        except httpx2.TransportError as error:
            # TransportError כולל timeout, חיבור שנכשל ושגיאות רשת אחרות
            logger.error(
                "tools request failed",
                extra={
                    "method": method,
                    "path": path,
                    "input": body,
                    "error": repr(error),
                    "durationMs": round((time.perf_counter() - started) * 1000),
                },
            )
            raise ToolSystemError(f"{method} {path} failed: {error!r}") from error

        logger.info(
            "tools request",
            extra={
                "method": method,
                "path": path,
                "input": body,
                "status": response.status_code,
                "output": response.text,
                "durationMs": round((time.perf_counter() - started) * 1000),
            },
        )
        return response

    def _require_ok(self, response: httpx2.Response) -> dict:
        # לסכמות ול-facets כל סטטוס חוץ מ-200 הוא תקלת מערכת. אין כאן קלט של המודל שאפשר לתקן.
        if response.status_code != 200:
            raise ToolSystemError(f"{response.request.url.path} returned status {response.status_code}")
        return self._json(response)

    def _json(self, response: httpx2.Response) -> dict:
        try:
            return response.json()
        except ValueError as error:
            raise ToolSystemError(f"{response.request.url.path} returned a body that is not JSON") from error
