# בדיקות ההגדרות: ערך חובה חסר מפיל את יצירת Settings, סוד לא מודפס, וכל ערך טכני נקרא ממשתנה סביבה.

import pytest
from pydantic import ValidationError

from app.config import Settings


@pytest.mark.parametrize("name", ["INTERNAL_API_KEY", "ANTHROPIC_API_KEY", "BACKEND_URL"])
def test_missing_required_value_fails(monkeypatch, name):
    monkeypatch.delenv(name, raising=False)
    with pytest.raises(ValidationError):
        Settings()


def test_secrets_are_hidden_when_printed(monkeypatch):
    monkeypatch.setenv("INTERNAL_API_KEY", "super-secret")
    monkeypatch.setenv("ANTHROPIC_API_KEY", "another-secret")
    settings = Settings()
    for secret in ("super-secret", "another-secret"):
        assert secret not in str(settings)
        assert secret not in repr(settings)


def test_defaults_match_spec():
    # ברירות המחדל מ-SPEC §8
    settings = Settings()
    assert settings.llm_provider == "anthropic"
    assert settings.llm_model == "claude-haiku-5-5"
    assert settings.llm_max_tokens == 4096
    assert settings.llm_effort == "medium"
    assert settings.max_tool_calls == 5
    assert settings.tool_timeout_seconds == 5
    # סבב אחד עם ניסיון חוזר אחד נכנס ב-60 השניות של ה-server (D-127)
    assert settings.llm_timeout_seconds == 20
    assert settings.llm_max_retries == 1


def test_model_and_prices_come_from_environment(monkeypatch):
    # החלפת מודל בלי שינוי קוד (D-02): רק משתני סביבה
    monkeypatch.setenv("LLM_MODEL", "claude-sonnet-5-5")
    monkeypatch.setenv("LLM_INPUT_PRICE_PER_MTOK", "2.0")
    monkeypatch.setenv("LLM_OUTPUT_PRICE_PER_MTOK", "10.0")
    settings = Settings()
    assert settings.llm_model == "claude-sonnet-5-5"
    assert settings.llm_input_price_per_mtok == 2.0
    assert settings.llm_output_price_per_mtok == 10.0
