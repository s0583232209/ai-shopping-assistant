# בדיקות ל-extract_products: אילו סימונים נשארים, ומה הלקוח רואה (D-15, AC-9, SPEC §5.5).

from app.markers import extract_products


def test_valid_marker_is_removed_from_clean_text_and_kept_in_marked_text():
    result = extract_products("מצאתי את Cloud Runner [P12] במחיר 279.", {12})

    assert result.product_ids == [12]
    assert result.clean_text == "מצאתי את Cloud Runner במחיר 279."
    assert result.marked_text == "מצאתי את Cloud Runner [P12] במחיר 279."


def test_double_marker_gives_one_id():
    # אותו מוצר מוזכר פעמיים: כרטיס אחד, אבל שני הסימונים נשארים בהיסטוריה
    result = extract_products("Cloud Runner [P12] קל, ו-Cloud Runner [P12] גם נוח.", {12})

    assert result.product_ids == [12]
    assert result.clean_text == "Cloud Runner קל, ו-Cloud Runner גם נוח."
    assert result.marked_text.count("[P12]") == 2


def test_ids_keep_the_order_of_appearance():
    result = extract_products("Street Pro [P17] או Cloud Runner [P12]", {12, 17})

    assert result.product_ids == [17, 12]


def test_id_not_in_allowed_ids_is_removed_everywhere():
    # המודל המציא מוצר 99, שלא הופיע בשום תוצאת Tool: אין כרטיס, והסימון נמחק גם מההיסטוריה
    result = extract_products("Cloud Runner [P12] ו-Ghost Shoe [P99].", {12})

    assert result.product_ids == [12]
    assert result.clean_text == "Cloud Runner ו-Ghost Shoe."
    assert result.marked_text == "Cloud Runner [P12] ו-Ghost Shoe."


def test_text_without_markers_is_unchanged():
    result = extract_products("אין לנו נעליים במידה הזו.", {12})

    assert result.product_ids == []
    assert result.clean_text == "אין לנו נעליים במידה הזו."
    assert result.marked_text == "אין לנו נעליים במידה הזו."


def test_marker_before_period_leaves_no_space():
    # הרווח שלפני הסימון נמחק יחד איתו, ולכן אין רווח לפני הנקודה
    result = extract_products("הכי מתאים לך Cloud Runner [P12].", {12})

    assert result.clean_text == "הכי מתאים לך Cloud Runner."


def test_broken_marker_is_not_caught():
    # "[P 12]" עם רווח אינו סימון: אין כרטיס, והטקסט נשאר כמו שהוא (AC-9)
    result = extract_products("Cloud Runner [P 12]", {12})

    assert result.product_ids == []
    assert result.clean_text == "Cloud Runner [P 12]"


def test_empty_allowed_ids_removes_every_marker():
    # שאלה בלי קריאה ל-Tool: שום מזהה לא תקין, גם אם הוא הופיע בהיסטוריה
    result = extract_products("Cloud Runner [P12] עדיין במלאי.", set())

    assert result.product_ids == []
    assert result.clean_text == "Cloud Runner עדיין במלאי."
    assert result.marked_text == "Cloud Runner עדיין במלאי."
