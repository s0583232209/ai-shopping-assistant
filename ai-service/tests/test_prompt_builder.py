# בדיקות build_system: הכללים הקבועים ראשונים, והערכים החוקיים בסוף (D-09, SPEC §5.4).

import pytest

from app.prompt_builder import FIXED_RULES, build_system

FACETS = {
    "categories": ["נעלי ספורט", "חולצות"],
    "audiences": ["נשים", "גברים"],
    "colors": ["לבן", "שחור"],
    "sizes": ["38", "M"],
}


def test_fixed_rules_come_first():
    assert build_system(FACETS).startswith(FIXED_RULES)


def test_valid_values_are_at_the_end():
    expected_end = (
        "Valid values:\n"
        "categories: נעלי ספורט, חולצות\n"
        "audiences: נשים, גברים\n"
        "colors: לבן, שחור\n"
        "sizes: 38, M"
    )
    assert build_system(FACETS).endswith(expected_end)


def test_values_change_with_facets():
    # ה-facets נשלפים בכל בקשה. צבע חדש במלאי מופיע בפרומפט בלי שינוי קוד.
    facets = {**FACETS, "colors": ["לבן", "שחור", "ורוד"]}
    assert "colors: לבן, שחור, ורוד" in build_system(facets)


def test_missing_facet_list_fails_clearly():
    facets = {key: value for key, value in FACETS.items() if key != "sizes"}
    with pytest.raises(KeyError):
        build_system(facets)
