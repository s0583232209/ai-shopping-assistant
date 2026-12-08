# מבני הנתונים של /chat: מה ה-server שולח, ומה ai-service מחזיר (API.md §2, SPEC §5.2).
# בקוד Python השמות ב-snake_case, וב-JSON ב-camelCase, דרך כינוי מפורש לכל שדה (D-50).

from typing import Literal

from pydantic import BaseModel, ConfigDict, Field


class HistoryMessage(BaseModel):
    role: Literal["user", "assistant"]
    content: str


class ChatRequest(BaseModel):
    history: list[HistoryMessage]
    message: str


class ChatResponse(BaseModel):
    # populate_by_name: מאפשר ליצור את האובייקט בקוד עם השמות ב-Python (reply_with_markers=...).
    # ב-JSON שיוצא, FastAPI משתמש בכינויים (replyWithMarkers).
    model_config = ConfigDict(populate_by_name=True)

    reply: str
    reply_with_markers: str = Field(alias="replyWithMarkers")
    product_ids: list[int] = Field(alias="productIds")
    outcome: Literal["ok", "tool_failure", "limit_reached", "llm_incomplete"]
