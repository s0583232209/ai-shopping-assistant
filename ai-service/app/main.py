# נקודת הכניסה של ai-service: יוצר את אפליקציית FastAPI ומחווט את הנתיבים, הלוגים, האבטחה והלולאה מול Claude.
# רק חיווט, בלי לוגיקה (D-50). הלוגיקה נמצאת ב-ChatLoop.

import truststore

# משתמשים במאגר התעודות של מערכת ההפעלה בכל חיבור TLS יוצא (D-58).
# חייב לרוץ לפני שנוצר לקוח HTTP כלשהו, ולכן הוא בראש הקובץ.
truststore.inject_into_ssl()

import logging  # noqa: E402
import time  # noqa: E402
import uuid  # noqa: E402
from contextlib import asynccontextmanager  # noqa: E402
from typing import Annotated  # noqa: E402

from fastapi import Depends, FastAPI, Request, Response  # noqa: E402

from app.chat_loop import ChatLoop  # noqa: E402
from app.config import get_settings  # noqa: E402
from app.llm_gateway import create_gateway  # noqa: E402
from app.log_setup import configure_logging, request_id_var  # noqa: E402
from app.schemas import ChatRequest, ChatResponse  # noqa: E402
from app.security import require_internal_key  # noqa: E402
from app.tools_gateway import ToolsGateway  # noqa: E402

# ההגדרות נקראות כבר בטעינת המודול: אם חסר משתנה חובה, השירות נופל מיד בעלייה,
# ולא בבקשה הראשונה.
settings = get_settings()
configure_logging(settings)

logger = logging.getLogger("ai_service")



@asynccontextmanager
async def lifespan(app: FastAPI):
    # רץ פעם אחת בעלייה (עד ה-yield) ופעם אחת בכיבוי (אחריו).
    # האובייקטים נבנים פעם אחת ומשותפים לכל הבקשות: לקוח HTTP אחד, ומטמון סכמות אחד (D-12).
    tools = ToolsGateway(settings)
    # LLM_PROVIDER לא מוכר נכשל כאן, בעלייה, ולא בבקשה הראשונה
    llm = create_gateway(settings)
    app.state.chat_loop = ChatLoop(llm, tools, settings)
    yield
    # בכיבוי: סוגרים את החיבורים הפתוחים ל-server
    await tools.aclose()


app = FastAPI(title="ai-service", lifespan=lifespan)


def get_chat_loop(request: Request) -> ChatLoop:
    # הלולאה שנבנתה ב-lifespan. ‏dependency נפרד, כדי שבבדיקות אפשר יהיה להחליף אותו (D-50).
    return request.app.state.chat_loop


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
async def chat(
    request: ChatRequest, loop: Annotated[ChatLoop, Depends(get_chat_loop)]
) -> ChatResponse:
    # כשל מול Anthropic לא נתפס: FastAPI מחזיר 500, וה-server מתרגם ל-503 (D-54)
    return await loop.run(request.history, request.message)


@app.get("/health")
async def health() -> dict[str, str]:
    # ל-ai-service אין מסד, ולכן "חי" פירושו שהתהליך עונה (P-11)
    return {"status": "ok"}
