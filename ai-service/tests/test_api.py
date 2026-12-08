# בדיקות הנתיבים של ai-service: אבטחה במפתח פנימי, ולידציה של הגוף, והתשובה הקבועה של השלד.

from app.main import SKELETON_REPLY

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


def test_chat_with_key_returns_fixed_reply(client, auth_headers):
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
        "reply": SKELETON_REPLY,
        "replyWithMarkers": SKELETON_REPLY,
        "productIds": [],
        "outcome": "ok",
    }


def test_health_returns_200_without_key(client):
    response = client.get("/health")
    assert response.status_code == 200
    assert response.json() == {"status": "ok"}
