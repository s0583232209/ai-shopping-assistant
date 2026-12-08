# פריטים פתוחים: הצעות (P-xx) ושאלות (O-xx)

> **שום דבר בקובץ הזה לא אושר.** כשפריט מאושר, מעבירים אותו ל-[DECISIONS.md](DECISIONS.md) עם מזהה D חדש, ומסמנים אותו כאן כ"הועבר ל-D-xx".
> Claude Code לא מממש פריט P בלי אישור, אלא אם המשימה אומרת במפורש "לפי ההצעה P-xx".

## שאלות פתוחות וחוסמות (O-xx)

| מזהה | שאלה | חוסם את | מי עונה |
|------|------|---------|---------|
| **O-01** | **תוכן הקטלוג:** אילו קטגוריות ומוצרים יהיו? (כ-30 מוצרים ב-4 עד 5 קטגוריות, הצעה מחבילת ההעברה). ההמלצה היא להישאר בתחום האופנה, כי המטלה מגדירה את הבעיה. המשתמש לא אישר במפורש, ובעבר העלה אפשרות לנושא אחר. התמונות ייבחרו לפי המוצרים | ‏`SeedData.json`, יום 1 | המשתמש |
| ~~O-02~~ | **הועבר ל-D-49 ול-D-44** | — | — |
| ~~O-03~~ | **הועבר ל-D-28:** ‏.NET 10, ‏Python 3.14, ‏Angular בגרסה האחרונה | — | — |
| **O-04** | **בדיקה טכנית:** האם טיפוס `VECTOR` ו-`VECTOR_DISTANCE` זמינים ב-SQL Server 2025 **Express**, בקונטיינר וב-Cloud SQL? אם לא: שמירה ב-`VARBINARY` וחישוב cosine ב-C#, וזה נרשם ב-README | ‏D-08, יום 1 | בדיקה בקוד |
| **O-05** | **בדיקה טכנית:** איזה מודל embeddings של Cohere ובאיזה ממד? בסיכום של הפרויקט הקודם צוינו embed-v5.0 בגרסאות pro ו-fast, עם output_dimension=1536. צריך לוודא שזה עדיין נכון, ושהממד עד 1998 (המקסימום של VECTOR ב-float32) | ‏D-08, יום 2 | בדיקה בתיעוד של Cohere |
| **O-06** | **בדיקה:** האם Haiku 5.5 עומד בסט ההערכה (עברית, בחירת Tools, סימונים)? אם לא, בוחנים מודל חזק יותר מול התקציב | יום 2 | סט ההערכה |
| **O-07** | מה המינימום ל-prompt caching ב-Haiku 5.5? (לא קריטי) | אופטימיזציה | בדיקה בתיעוד |
| **O-10** | אזור בענן: לבחור לפי מחיר Cloud SQL (D-36) | 3.3 | בדיקה |
| ~~O-13~~ | **הועבר ל-D-51:** מבנה הפרויקטים ב-server | — | — |
| **O-08** | האם צריך דף קטלוג (`GET /api/products`) בנוסף לצ'אט? לפי חבילת ההעברה זה אופציונלי, ולא הוחלט | ממשק | המשתמש |

## הצעות שממתינות לאישור (P-xx)

### מבנה וכלים
| מזהה | ההצעה | נימוק קצר |
|------|-------|-----------|
| **P-01** | **מבנה המאגר:** `frontend/` (Angular), ‏`backend/` (.NET, כולל `Shop.Api` ו-`Shop.Api.Tests`), ‏`ai-service/` (Python), ‏`docs/`, ‏`CLAUDE.md`, ‏`docker-compose.yml`, ‏`.env.example`, ‏`README.md` | מאגר אחד, ותיקייה לכל שירות |
| **P-02** | **גרסאות:** ‏.NET 10 (LTS), ‏Python 3.12 (כמו בפרויקטים הקודמים), ‏Angular בגרסה היציבה האחרונה (לוודא בהתקנה), ‏EF Core התואם ל-.NET 10, והאימג' `mcr.microsoft.com/mssql/server:2025-latest` עם `MSSQL_PID=Express` | ‏LTS ויציבות |
| **P-03** | **Python:** ‏FastAPI, ‏Pydantic v2, ‏pydantic-settings, ‏httpx (קריאות ל-.NET), ה-SDK הרשמי של Anthropic, ‏pytest ו-truststore (נטפרי) | מוכר למשתמש מ-focus-flow |
| **P-04** | *(המבנה הכללי נקבע ב-D-51. השמות בתוך כל פרויקט נקבעים בשלב ב', בכרטיס 0.4)* **שמות מחלקות ב-.NET:** כפי שמופיעים ב-[SPEC.md](SPEC.md) ובתרשים המחלקות ב-[ARCHITECTURE.md](ARCHITECTURE.md) | פירוק לפי אחריות |
| **P-05** | **Angular:** רכיבים עצמאיים (standalone). ‏`ChatPageComponent`, ‏`MessageBubbleComponent`, ‏`ProductCardComponent`, ‏`WaitingIndicatorComponent`, ‏`ChatApiService`, ‏`SessionService`. ‏`dir="rtl"`. בלי ספריית UI חיצונית | מינימום מושגים, כי ל-Angular יש הכי פחות ניסיון |
| **P-06** | **Minimal API או Controllers ב-.NET:** ההצעה היא Controllers, כי הם מפורשים וקל להסביר אותם | פשטות להסבר |

### חוזים ונתיבים
| מזהה | ההצעה |
|------|-------|
| **P-07** | נתיבים: `POST /api/chat`, ‏`GET /health` (ב-.NET), ‏`GET /tools/schema`, ‏`GET /tools/facets`, ‏`POST /tools/{name}` (ב-.NET, מוגנים במפתח), ‏`POST /chat`, ‏`GET /health` (ב-Python). פירוט ב-[API.md](API.md) |
| **P-08** | ‏`search_products.limit`: ברירת מחדל 5, ומקסימום 10 |
| **P-09** | ‏`SessionId`: ‏`crypto.randomUUID()`, נשמר ב-`sessionStorage`, כך שכל לשונית מקבלת שיחה נפרדת |
| **P-10** | ‏CORS ב-.NET: רק המקור של Angular |
| **P-11** | ‏`/health` ב-.NET בודק חיבור למסד (200 או 503). ב-Python מחזיר 200. בדומה ל-focus-flow |
| **P-12** | הגבלת קצב: כשחורגים מוחזר 429 עם הודעה קבועה בעברית |

### AI ונתונים
| מזהה | ההצעה |
|------|-------|
| **P-13** | הטקסט ל-embedding של מוצר: שם, תיאור, קטגוריה וקהל |
| **P-14** | ה-embeddings של המוצרים מחושבים בזמן טעינת נתוני הדמו, ונשמרים ב-`Products.Embedding`. embedding של השאלה מחושב רק כשנשלח `text` |
| **P-15** | טיוטת פרומפט המערכת, ב-[SPEC.md](SPEC.md) סעיף 5.4 |
| **P-16** | נוסח ההודעות הקבועות (תקלה, חריגה ממספר הקריאות, הגבלת קצב), ב-[SPEC.md](SPEC.md) סעיף 7 |
| **P-17** | שמות המפתחות ב-`StoreSettings`: `AlternativePriceTolerancePercent=15`, ‏`AlternativeSizeStep=1`, ‏`AlternativesPerType=1` |
| **P-18** | קודי `reason` לחלופות: `SIZE_NEARBY`, ‏`PRICE_ABOVE_MAX`, ‏`OTHER_COLOR` |
| **P-19** | קודי שגיאה ב-400: `INVALID_VALUE`, ‏`MISSING_FIELD`, ‏`INVALID_STRICT`, ‏`NOT_FOUND` |
| **P-20** | מקרי קצה מכוונים בקטלוג: פריט שאזל במידה מסוימת וזמין במידה סמוכה, פריט שמחירו כ-10% מעל תקרה נפוצה (למשל 329 מול 300), וקטגוריה עם קהל יחיד |

### ענן
| מזהה | ההצעה |
|------|-------|
| **P-21** | שלושה שירותי Cloud Run באזור `me-west1` (תל אביב, כמו ב-focus-flow), ו-Cloud SQL באותו אזור |
| **P-22** | שמות סודות ב-Secret Manager: `anthropic-api-key`, ‏`cohere-api-key`, ‏`internal-api-key`, ‏`sql-connection-string` |
| **P-23** | ‏Angular מוגש מקונטיינר nginx ב-Cloud Run |
| **P-24** | שירות ה-Python ציבורי טכנית (עד שיהיה IAM), ומוגן במפתח בלבד |

### בדיקות
| מזהה | ההצעה |
|------|-------|
| **P-25** | שכבות הבדיקה וסט ההערכה, כמפורט ב-[TEST_PLAN.md](TEST_PLAN.md) |
| **P-26** | קריטריוני הקבלה ב-[SPEC.md](SPEC.md) סעיף 2 |