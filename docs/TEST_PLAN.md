# תוכנית בדיקות *(P-25: הקובץ הוא הצעה שממתינה לאישור, חוץ מסט ההערכה, שאושר ב-D-136)*

**המטרה:** הבדיקות מכוונות לשתי הדרישות המפורשות שהכי קל להפר:
1. מחירים ומלאי אמיתיים בלבד.
2. התנהגות הגיונית כשאין התאמה.

## שכבות

| שכבה | כלי | מה נבדק | קריטריון קבלה |
|------|-----|---------|----------------|
| ‏.NET יחידה *(D-78)* | xUnit ב-`Shop.Services.Tests`, עם fakes כתובים ביד ל-Repositories ולשירותים החיצוניים, בלי מסד | ‏`AlternativesFinder`: כל `reason`, כיבוד `strict`, אחת מכל סוג, קטגוריה וקהל לא מורפים, וה-`ProductQuery` שנבנה. ‏`ProductSearchService`, ‏`CatalogValueResolver` (ערך לא מוכר מחזיר `allowed`), ה-Tools, ‏`ChatService`, ‏`ProductCardBuilder`, ‏`ImageSelector`, ‏`PriceCalculator` | AC-1, AC-4, AC-5, AC-6 |
| ‏.NET שאילתת החיפוש *(D-78)* | xUnit ב-`Shop.Infrastructure.Tests`, מול SQL Server בקונטיינר. `Category=Integration`, לא רץ כברירת מחדל | ‏`CatalogRepository.SearchAsync`: כל מסנן, הסתרת וריאנט עם מלאי 0, טווחי החלופות ודירוג וקטורי | AC-1, AC-4 |
| ‏.NET סנכרון סכמות | xUnit | לכל `ITool`, שמות המאפיינים ב-`InputType` (ב-camelCase) שווים למפתחות ב-`InputSchema.properties` | AC-13 |
| ‏.NET אינטגרציה | xUnit עם `WebApplicationFactory` ומסד בדיקה | ‏`/tools/*` מחזיר נתונים מהמסד ולא נתונים קבועים. 401 בלי מפתח. 400 עם הגוף הנכון. ‏`/api/chat`: מעל 500 תווים מחזיר 400, ומעל 20 בקשות בדקה מחזיר 429 (עם `IAiServiceClient` מדומה) | AC-11, AC-12 |
| ‏Python יחידה *(D-50)* | pytest עם anyio, ‏`FakeLlm` ו-`FakeToolsGateway` | הלולאה: מסלול תקין, ‏400 שחוזר למודל, ‏`ToolSystemError` שעוצר בלי קריאה נוספת למודל, כשל ב-facets, עצירה ב-`MAX_TOOL_CALLS`, ‏`llm_incomplete`, שני Tools בהודעה אחת, ואיסוף `allowed_ids` | AC-8, ‏AC-14 |
| ‏Python לקוח Tools *(D-50)* | pytest עם `httpx2.MockTransport` | מיפוי 200, ‏400, ‏401, ‏404, ‏5xx ו-timeout. סכמות נשלפות פעם אחת. הכותרות נשלחות | — |
| ‏Python סימונים | pytest | ‏`extract_products`: כל מקרי סעיף 5.5 ב-SPEC | AC-9 |
| ‏Python ‏API ולוגים *(D-50)* | pytest עם TestClient | ‏`/chat` מחזיר 401 בלי מפתח, ו-422 לגוף לא תקין. הלוג הוא JSON, כולל מזהה בקשה, ובלי סודות | AC-12 |
| הערכה | pytest מול LLM אמיתי ו-backend אמיתי, מסומן כ-`eval` ולא רץ כברירת מחדל | כ-10 שאלות (למטה) | AC-3, AC-5, AC-7, AC-10 |
| Angular | vitest, דרך `ng test` | ‏`ChatPanel` מציג תשובה וכרטיסים, ושגיאה כהודעת מערכת, ושולח שאלה לדוגמה בלחיצה. ‏`WaitingIndicator` מחליף טקסט לפי זמן. ‏`errorMessageFor`. ‏`formatText` ו-`MessageBubble`: מודגש, רשימות, `**` בלי סגירה, ו-HTML מהשרת שנשאר טקסט (D-144) | AC-2 |
| מקצה לקצה | ידני, בענן | השאלה מהמטלה, מקרה בלי התאמה, ושאלת המשך | AC-1, AC-5, AC-10 |

**מסד הבדיקה (D-78):** לוגיקה נבדקת בלי מסד. השאילתה עצמה נבדקת מול SQL Server של docker compose. ‏EF InMemory נפסל, כי הוא לא תומך ב-`VECTOR_DISTANCE`. שורת האינטגרציה עם `WebApplicationFactory` עדיין הצעה (P-25).

## סט ההערכה (D-136)

**אושר ב-D-136** (שאר הקובץ עדיין P-25). השאלות הסופיות, מה כל אחת בודקת, והתוצאות: [EVAL_RESULTS.md](EVAL_RESULTS.md).

- **E-1 עד E-10:** שאלות כיול, מותאמות לקטלוג הסופי. מולן משנים את הפרומפט.
- **G-1 עד G-7:** שאלות הכללה, שלא מכיילים מולן (D-136).
- כל שאלה רצה 3 פעמים, מול `ChatLoop` אמיתי, ‏Claude אמיתי וה-server של docker compose.
- **בכל שאלה נבדק:**
  - ‏`outcome` הוא `ok`.
  - כל מחיר בטקסט קיים בתוצאות ה-Tools של אותה שאלה (AC-3).
  - אין חיפוש חוזר עם פחות אילוצים (D-137).
- **הקוד:** ‏`ai-service/evals/test_eval.py` (השאלות) ו-`evals/eval_checks.py` (הבדיקות). לפונקציות הבדיקה יש בדיקות יחידה ב-`tests/test_eval_checks.py`.

**הרצה** (מתוך `ai-service/`, עם `docker compose up -d postgres server`):
```
$env:BACKEND_URL = "http://localhost:5255"
# INTERNAL_API_KEY and ANTHROPIC_API_KEY from .env
.venv\Scripts\python.exe -m pytest evals -m eval -v              # E and G
.venv\Scripts\python.exe -m pytest evals -m eval -k "not test_g"  # E only
.venv\Scripts\python.exe -m pytest evals -m eval -k "test_g"      # G only
```
- **למה `-k "not test_g"` ולא `-k "test_e"`:** ‏`-k` מתאים גם לשם הקובץ (`test_eval.py`), ולכן `test_e` היה תופס גם את G.
- **מודל אחר:** `$env:LLM_MODEL`, יחד עם `LLM_INPUT_PRICE_PER_MTOK` ו-`LLM_OUTPUT_PRICE_PER_MTOK`, כדי שהעלות בדוח תהיה נכונה.
- **בלי `COHERE_API_KEY` ב-server:** החיפוש לפי `text` לא מדורג, ו-E-5, ‏E-8 ו-E-10 לא אומרות כלום על המודל.
