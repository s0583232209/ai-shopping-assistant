# הכנה משותפת לבדיקות: משתני סביבה של בדיקה, ולקוח HTTP שמדבר עם האפליקציה בלי רשת.

import os

# חייב לרוץ לפני ש-app.main נטען, כי שם נקראות ההגדרות. ערכים של בדיקה בלבד, לא סודות אמיתיים.
TEST_INTERNAL_KEY = "test-internal-key-1234"
TEST_ANTHROPIC_KEY = "test-anthropic-key-5678"
os.environ["INTERNAL_API_KEY"] = TEST_INTERNAL_KEY
os.environ["ANTHROPIC_API_KEY"] = TEST_ANTHROPIC_KEY
# כתובת שלא קיימת: אם בדיקה כלשהי תנסה לפנות לרשת בטעות, היא תיכשל ולא תגיע לשרת אמיתי
os.environ["BACKEND_URL"] = "http://backend.invalid"

import pytest  # noqa: E402
from fastapi.testclient import TestClient  # noqa: E402

from app.chat_loop import ChatLoop  # noqa: E402
from app.config import get_settings  # noqa: E402
from app.main import app, get_chat_loop  # noqa: E402
from tests.fakes import FakeLlm, FakeToolsGateway, text_response  # noqa: E402

FAKE_REPLY = "תשובה מהמודל המדומה"


@pytest.fixture
def fake_llm() -> FakeLlm:
    # מספיק תשובות לכמה בקשות באותה בדיקה
    return FakeLlm([text_response(FAKE_REPLY) for _ in range(5)])


@pytest.fixture
def client(fake_llm):
    # בלי with: ה-lifespan לא רץ, ולכן לא נוצרים לקוחות אמיתיים ל-Anthropic ול-server.
    # במקום הלולאה האמיתית, ‏/chat מקבל לולאה עם LLM ו-Tools מדומים.
    loop = ChatLoop(fake_llm, FakeToolsGateway({}), get_settings())
    app.dependency_overrides[get_chat_loop] = lambda: loop
    yield TestClient(app)
    app.dependency_overrides.clear()


@pytest.fixture
def auth_headers() -> dict[str, str]:
    return {"X-Internal-Key": TEST_INTERNAL_KEY, "X-Request-Id": "req-test-1"}
