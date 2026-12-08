# נקודת הכניסה של ai-service: יוצר את אפליקציית FastAPI ומחווט את הנתיבים, הלוגים והאבטחה.
# בכרטיס 1.7א, ‏/chat מחזיר תשובה קבועה. בכרטיס 2.2 היא תוחלף בלולאה מול Claude.

import truststore

# משתמשים במאגר התעודות של מערכת ההפעלה בכל חיבור TLS יוצא (D-58).
# חייב לרוץ לפני שנוצר לקוח HTTP כלשהו, ולכן הוא בראש הקובץ.
truststore.inject_into_ssl()

import logging  # noqa: E402
import time  # noqa: E402
import uuid  # noqa: E402

from fastapi import Depends, FastAPI, Request, Response  # noqa: E402

from app.config import get_settings  # noqa: E402
from app.log_setup import configure_logging, request_id_var  # noqa: E402
from app.schemas import ChatRequest, ChatResponse  # noqa: E402
from app.security import require_internal_key  # noqa: E402

# ההגדרות נקראות כבר בטעינת המודול: אם חסר משתנה חובה, השירות נופל מיד בעלייה,
# ולא בבקשה הראשונה.
settings = get_settings()
configure_logging(settings)

logger = logging.getLogger("ai_service")

# התשובה הקבועה של השלד. באנגלית, כדי שיהיה ברור שזה לא טקסט למשתמש. נמחקת בכרטיס 2.2.
SKELETON_REPLY = "ai-service skeleton: message received."

app = FastAPI(title="ai-service")


@app.middleware("http")
async def log_requests(request: Request, call_next) -> Response:
    # מזהה הבקשה מגיע מה-client דרך ה-server (D-47). אם הוא חסר, יוצרים חדש ולא מפילים את הבקשה (D-53).
    request_id = request.headers.get("x-request-id")
    generated = request_id is None
    if generated:
        request_id = str(uuid.uuid4())
    token = request_id_var.set(request_id)

    try:
        if generated:
            logger.warning("X-Request-Id header is missing, generated a new id")

        started = time.perf_counter()
        request_body = await request.body()
        logger.info(
            "request received",
            extra={
                "method": request.method,
                "path": request.url.path,
                # הכותרות נרשמות במלואן. ערך X-Internal-Key מוסתר ב-SecretRedactingFilter.
                "headers": dict(request.headers),
                "body": request_body.decode("utf-8", errors="replace"),
            },
        )

        try:
            response = await call_next(request)
        except Exception:
            logger.exception(
                "request failed",
                extra={"durationMs": round((time.perf_counter() - started) * 1000)},
            )
            raise

        # גוף התשובה מגיע כזרם. קוראים אותו כדי לרשום אותו, ובונים תשובה חדשה עם אותו תוכן.
        response_body = b"".join([chunk async for chunk in response.body_iterator])
        logger.info(
            "response sent",
            extra={
                "status": response.status_code,
                "durationMs": round((time.perf_counter() - started) * 1000),
                "body": response_body.decode("utf-8", errors="replace"),
            },
        )
        return Response(
            content=response_body,
            status_code=response.status_code,
            headers=dict(response.headers),
            media_type=response.media_type,
        )
    finally:
        request_id_var.reset(token)


@app.post("/chat", dependencies=[Depends(require_internal_key)])
async def chat(request: ChatRequest) -> ChatResponse:
    return ChatResponse(
        reply=SKELETON_REPLY,
        reply_with_markers=SKELETON_REPLY,
        product_ids=[],
        outcome="ok",
    )


@app.get("/health")
async def health() -> dict[str, str]:
    # ל-ai-service אין מסד, ולכן "חי" פירושו שהתהליך עונה (P-11)
    return {"status": "ok"}
