# בדיקות הלוגים (D-53): כל שורה היא JSON, עם מזהה בקשה, ובלי ערכי סודות.

import io
import json
import logging

import pytest

from app.config import get_settings
from app.log_setup import configure_logging
from tests.conftest import TEST_ANTHROPIC_KEY, TEST_INTERNAL_KEY


@pytest.fixture
def log_stream():
    # מפנים את הלוגים לזרם בזיכרון, כדי לקרוא אותם בבדיקה. בסוף מחזירים ל-stdout.
    stream = io.StringIO()
    configure_logging(get_settings(), stream=stream)
    yield stream
    configure_logging(get_settings())


def read_lines(stream: io.StringIO) -> list[dict]:
    # json.loads נכשל אם שורה כלשהי אינה JSON תקין, וזו חלק מהבדיקה
    return [json.loads(line) for line in stream.getvalue().splitlines() if line]


def service_lines(stream: io.StringIO) -> list[dict]:
    # רק השורות של השירות. ‏TestClient עצמו כותב שורה משלו, מחוץ לבקשה, ולכן בלי מזהה בקשה.
    return [line for line in read_lines(stream) if line["logger"] == "ai_service"]


def test_every_line_is_json_with_request_id_from_header(client, auth_headers, log_stream):
    client.post("/chat", json={"history": [], "message": "שלום"}, headers=auth_headers)

    assert read_lines(log_stream)  # כל השורות, כולל של TestClient, הן JSON תקין
    lines = service_lines(log_stream)
    assert len(lines) >= 2  # בקשה ותשובה
    assert all(line["requestId"] == "req-test-1" for line in lines)

    request_line = next(line for line in lines if line["message"] == "request received")
    assert "שלום" in request_line["body"]
    response_line = next(line for line in lines if line["message"] == "response sent")
    assert response_line["status"] == 200
    assert "durationMs" in response_line


def test_missing_request_id_is_generated_with_warning(client, log_stream):
    client.get("/health")

    lines = service_lines(log_stream)
    warning = next(line for line in lines if line["level"] == "WARNING")
    generated_id = warning["requestId"]
    assert generated_id not in ("", "-")
    # כל השורות של אותה בקשה עם אותו מזהה שנוצר
    assert all(line["requestId"] == generated_id for line in lines)


def test_internal_key_never_appears_in_logs(client, auth_headers, log_stream):
    client.post("/chat", json={"history": [], "message": "x"}, headers=auth_headers)
    # גם כשמישהו כותב את הערך ישירות להודעה או ל-extra
    logging.getLogger("test").info(
        "key is %s", TEST_INTERNAL_KEY, extra={"nested": {"value": [TEST_INTERNAL_KEY]}}
    )

    output = log_stream.getvalue()
    assert TEST_INTERNAL_KEY not in output
    assert "***" in output


def test_anthropic_key_never_appears_in_logs(log_stream):
    # מפתח Anthropic מוסתר לפי הערך שלו, גם בהודעה וגם בשדה מקונן (D-53)
    logging.getLogger("test").info(
        "key is %s", TEST_ANTHROPIC_KEY, extra={"nested": {"value": [TEST_ANTHROPIC_KEY]}}
    )

    output = log_stream.getvalue()
    assert TEST_ANTHROPIC_KEY not in output
    assert "***" in output


def test_sensitive_headers_are_redacted_by_name(client, log_stream):
    # ערך שאינו ברשימת הסודות, אבל בכותרת רגישה, מוסתר לפי שם הכותרת
    client.get("/health", headers={"Authorization": "Bearer abc-xyz"})

    output = log_stream.getvalue()
    assert "abc-xyz" not in output
