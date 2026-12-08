# בדיקות ההגדרות: ערך חובה חסר מפיל את יצירת Settings, וסוד לא מודפס.

import pytest
from pydantic import ValidationError

from app.config import Settings


def test_missing_internal_key_fails(monkeypatch):
    monkeypatch.delenv("INTERNAL_API_KEY", raising=False)
    with pytest.raises(ValidationError):
        Settings()


def test_secret_is_hidden_when_printed(monkeypatch):
    monkeypatch.setenv("INTERNAL_API_KEY", "super-secret")
    settings = Settings()
    assert "super-secret" not in str(settings)
    assert "super-secret" not in repr(settings)
