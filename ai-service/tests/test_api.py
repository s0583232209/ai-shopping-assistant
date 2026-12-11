# בדיקות הנתיבים של ai-service: אבטחה במפתח פנימי, ולידציה של הגוף, החיווט ל-ChatLoop, ו-health.

from fastapi.testclient import TestClient

from app.chat_loop import ChatLoop
from app.config import get_settings
from app.llm_gateway import AnthropicGateway
from app.main import app, get_chat_loop
from app.tools_gateway import ToolsGateway
from tests.conftest import FAKE_REPLY
from tests.fakes import FailingLlm, FakeToolsGateway

VALID_BODY = {"history": [], "message": "שלום"}


def test_chat_without_key_returns_401(client):
    response = client.post("/chat", json=VALID_BODY)
    assert response.status_code == 401


def test_chat_with_wrong_key_returns_401(client):
    response = client.post("/chat", json=VALID_BODY, headers={"X-Internal-Key": "wrong"})
    assert response.status_code == 401


def test_chat_with_invalid_body_returns_422(client, auth_headers):
    # חסר השדה message, ו-role לא חוקי
    body = {"history": [{"role": "system", "content": "x"}]}
    response = client.post("/chat", json=body, headers=auth_headers)
    assert response.status_code == 422


def test_chat_runs_the_loop_and_returns_its_answer(client, auth_headers, fake_llm):
    body = {
        "history": [
            {"role": "user", "content": "יש נעליים?"},
            {"role": "assistant", "content": "כן"},
        ],
        "message": "במידה 38?",
    }
    response = client.post("/chat", json=body, headers=auth_headers)

    assert response.status_code == 200
    # השמות ב-JSON ב-camelCase, לפי החוזה ב-API.md §2
    assert response.json() == {
        "reply": FAKE_REPLY,
        "replyWithMarkers": FAKE_REPLY,
        "productIds": [],
        "outcome": "ok",
    }
    # הלולאה קיבלה את ההיסטוריה ואת ההודעה החדשה, בסדר הנכון
    assert fake_llm.calls[0]["messages"] == [
        {"role": "user", "content": "יש נעליים?"},
        {"role": "assistant", "content": "כן"},
        {"role": "user", "content": "במידה 38?"},
    ]


def test_startup_builds_the_real_loop():
    # עם with, ה-lifespan רץ. יצירת הלקוחות לא פונה לרשת, ולכן הבדיקה בטוחה.
    with TestClient(app):
        loop = app.state.chat_loop
        assert isinstance(loop, ChatLoop)
        assert isinstance(loop.llm, AnthropicGateway)
        assert isinstance(loop.tools, ToolsGateway)


def test_health_returns_200_without_key(client):
    response = client.get("/health")
    assert response.status_code == 200
    assert response.json() == {"status": "ok"}


def test_llm_failure_returns_500(auth_headers):
    # D-54: כשל מול Anthropic לא נתפס בלולאה. ‏FastAPI מחזיר 500, וה-server מתרגם ל-503.
    loop = ChatLoop(FailingLlm(), FakeToolsGateway({}), get_settings())
    app.dependency_overrides[get_chat_loop] = lambda: loop
    try:
        # raise_server_exceptions=False: מחזיר את תשובת ה-500 במקום לזרוק את החריגה לתוך הבדיקה
        client = TestClient(app, raise_server_exceptions=False)
        response = client.post("/chat", json=VALID_BODY, headers=auth_headers)
    finally:
        app.dependency_overrides.clear()

    assert response.status_code == 500
