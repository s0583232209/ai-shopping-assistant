# CLAUDE.md: ai-service (Python)

> בנוסף ל-CLAUDE.md הראשי. כאן רק כללים שרלוונטיים לשכבה הזו.
> מאושר (D-60). שינוי בקובץ דורש אישור, ונרשם ב-`docs/DECISIONS.md`.
> הפירוק המלא ב-`docs/SPEC.md` §5, ובתרשימים ב-`docs/ARCHITECTURE.md` §5 ו-§9.

## מבנה (D-50)
- כל קובץ עושה דבר אחד. ‏`chat_loop.py` הוא הקובץ היחיד שמכיר את כל השאר.
- `main.py` רק מחווט. אין בו לוגיקה.
- תלויות מועברות **בבנאי**, בלי ספריית DI. כך מחליפים אותן במימוש מדומה בבדיקות.

## אסינכרוני (D-51)
- `async def` בכל השכבות: ‏`AsyncAnthropic`, ‏`httpx2.AsyncClient` (D-52).
- אין קריאה חוסמת (`time.sleep`, לקוח HTTP סינכרוני) בתוך קוד אסינכרוני.

## LLM (D-02, ‏D-56)
- רק `llm_gateway.py` מייבא את `anthropic`. אף קובץ אחר לא מכיר את ה-SDK.
- `raw_content` של תשובת המודל חוזר להיסטוריה של הלולאה **בלי שום שינוי**, כולל בלוקי thinking (D-57).
- כל תוצאות ה-Tools של סבב אחד חוזרות **בהודעת user אחת**.
- ‏`stop_reason` שהוא `max_tokens` או `refusal` מחזיר `llm_incomplete` (D-55).
- המודל והפרמטרים הטכניים מגיעים רק ממשתני סביבה.

## Tools (D-12, ‏D-13)
- ai-service לא מכיר שמות של Tools בקוד. הוא מקבל אותם מ-`/tools/schema`.
  - יוצא מן הכלל: `collect_product_ids` מכיר את מבנה התוצאות (`matches`, ‏`alternatives`, ‏`productId`).
- Tool חדש ב-server לא דורש שינוי כאן.
- 400 מוחזר למודל כ-`is_error`. כל השאר (401, ‏404, ‏5xx, ‏timeout, רשת) זורק `ToolSystemError`, והמודל לא נקרא שוב.

## מצב
- אין מצב בין בקשות, חוץ ממטמון הסכמות ב-`ToolsGateway`.

## לוגים (D-47, ‏D-53)
- רק דרך `logging` עם ההגדרות מ-`log_setup.py`. בלי `print`.
- סודות נשמרים רק כ-`SecretStr`. לא מכניסים ערך של סוד למחרוזת לוג.
- כל קריאה יוצאת ל-server נשלחת עם `X-Request-Id` מתוך `request_id_var`.

## בדיקות
- בלי רשת בבדיקות יחידה: `FakeLlm`, ‏`FakeToolsGateway` (ב-`tests/fakes.py`), ו-`httpx2.MockTransport`.
- בדיקות אסינכרוניות מסומנות `@pytest.mark.anyio`.
- בדיקות מול LLM אמיתי מסומנות `@pytest.mark.eval`.
- הרצה, מתוך `ai-service/`: `pytest -m "not eval"`.

## ה-server (D-122)
- ai-service פונה ל-server רק דרך `BACKEND_URL`. בדיקה ידנית רצה מול ה-server האמיתי.
- השרת המדומה (D-65) נמחק בכרטיס 2.2. מסלולי כשל נבדקים בבדיקות היחידה.
- ai-service תלוי ב-server, ולא להפך. אין בדיקה בעלייה שה-server זמין: הסכמות וה-facets נשלפים בבקשה.

## נטפרי (D-58)
- `truststore.inject_into_ssl()` רץ בעליית השירות.
- **אסור** לכבות בדיקת תעודות (`verify=False`) בשום מקום.
- `app/tls.py` מסיר רק את `VERIFY_X509_STRICT`, כי לתעודות השורש הישנות של נטפרי אין `keyUsage`. בדיקת התעודה ובדיקת שם השרת נשארות פעילות (D-124).
