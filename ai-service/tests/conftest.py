# הכנה משותפת לבדיקות: משתני סביבה של בדיקה, ולקוח HTTP שמדבר עם האפליקציה בלי רשת.

import os

# חייב לרוץ לפני ש-app.main נטען, כי שם נקראות ההגדרות. ערך של בדיקה בלבד, לא סוד אמיתי.
TEST_INTERNAL_KEY = "test-internal-key-1234"
os.environ["INTERNAL_API_KEY"] = TEST_INTERNAL_KEY

import pytest  # noqa: E402
from fastapi.testclient import TestClient  # noqa: E402

from app.main import app  # noqa: E402


@pytest.fixture
def client() -> TestClient:
    return TestClient(app)


@pytest.fixture
def auth_headers() -> dict[str, str]:
    return {"X-Internal-Key": TEST_INTERNAL_KEY, "X-Request-Id": "req-test-1"}
