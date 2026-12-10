# HANDOFF: נקודת כניסה לכל שיחה חדשה

> קרא את הקובץ הזה **ראשון**. הוא מחליף את "חבילת ההעברה" הישנה (המסמך "חלק ב'" בפרויקט). שם ההצעות וההחלטות מעורבבות, וחלק מההצעות כבר לא רלוונטיות.
> עודכן: כרטיס 2.1 (‏embeddings ודירוג לפי `text`), על הענף `card-2.1-text-embeddings`. הקוד כתוב, 126 בדיקות יחידה ו-24 בדיקות אינטגרציה עוברות, וה-embeddings של 30 המוצרים נשמרו. נשאר: commit, ‏PR וסגירת הכרטיס ב-Trello. הבא: כרטיס 2.2.

## 1. מה הפרויקט, בשלוש שורות
1. מטלת בית למשרת Fullstack & AI באלעד מערכות ירושלים: עוזר קניות בעברית חופשית לחנות אופנה בסגנון Next, שעונה רק לפי מלאי ומחירים אמיתיים, ומתנהג בהיגיון כשאין התאמה.
2. ‏Angular פונה ל-.NET. ‏.NET מחזיק את SQL Server ומממש את ה-Tools. ‏Python מנהל את הלולאה מול Claude Haiku 5.5, וניגש לנתונים רק דרך ה-Tools של .NET. הכול רץ ב-GCP.
3. ‏4 ימי עבודה. בראיון ההמשך המפתח יסביר את הקוד ויוסיף פיצ'ר קטן בזמן אמת.

## 2. כללי העבודה עם המשתמש (מחייבים)
- **לא ממציאים:** לא דרישות, לא נתונים ולא פרטים על המבחן או הראיון. כל דבר שלא אושר מסומן **הצעה (P-xx)**.
- **שואלים** כל דבר לא ברור, בעברית, לפני שבונים על הנחה.
- **עונים בעברית.** בקוד: מזהים באנגלית, והערות בעברית.
- **קוד פשוט** שהמשתמש יכול להסביר שורה אחר שורה. מסבירים כל חלק שנכתב.
- **עומק עדיף על רוחב.**
- **כל החלטה מתועדת** ב-DECISIONS.md, כולל מה נפסל ולמה, כי זה נכנס ל-README.
- המשתמש מעדיף לעבור על החלטות **אחת אחת**, עם שיקולים מפורטים לכל אפשרות. כשמשהו לא ברור לו, מסבירים עם דוגמה קונקרטית של מה נשלח ומה חוזר.
- **בטקסט עם עברית**, הקוד ותרשימי הזרימה בתוך בלוקים צריכים להיות באנגלית בלבד, כדי שהכיוון מימין לשמאל לא יתבלגן. ההסבר נכתב בעברית מחוץ לבלוק.

## 2א. קישורים
- לוח Trello: https://trello.com/b/uXnMWFcd (הרשימות: ToDo, ‏Ready To Check, ‏Blocked, ‏Done). ‏Trello הוא מקור האמת למשימות (D-42). ‏Claude Code לא קורא ממנו ולא כותב אליו בלי אישור מפורש לכל פעולה (D-70).
- מאגר: https://github.com/s0583232209/ai-shopping-assistant (המשתמש עושה commits, D-44)

## 3. מצב נוכחי
> **חשוב:**
> - `CLAUDE.md` **אושר** (D-46).
> - שלב א' של הארכיטקטורה (השכבות והחוזים) **אושר**.
> - שלב ב' (הפירוק למחלקות ולקבצים):
>   - **ai-service אושר** (D-50 עד D-60, כרטיס 0.2). הכללים של השכבה ב-`ai-service/CLAUDE.md`.
>   - **client: הפירוק לרכיבים אושר** (D-63: דף קטלוג וצ'אט בצד שמאל. ‏D-64: תרשים הרכיבים). הפרטים (‏SessionId, ‏apiBaseUrl, שגיאות, בדיקות וכו') עדיין פתוחים בכרטיס 0.3.
>   - **server: הפירוק אושר** (D-71 עד D-79, כרטיס 0.4), על בסיס המבנה הכללי (D-41, ‏D-66 עד D-69). העיקרון המרכזי: שכבת Services לא יודעת שום דבר על המסד (D-74). הכללים של השכבה ב-`server/CLAUDE.md`. הכרטיסים המפורטים נפתחו ב-Trello.
> - אין קוד בשכבה לפני ששלב ב' שלה מאושר.
> - סדר ההתחלה: ai-service, ‏client ושלד המאגר קודם, ואחריהם ה-server (D-48).
- **החלטות:** ‏D-01 עד D-25 סגורות. הרשימה המלאה ב-[DECISIONS.md](DECISIONS.md).
- **מסמכים:** ‏SPEC, ‏API, ‏ARCHITECTURE (עם UML ותרשימי רצף), ‏TEST_PLAN, ‏WORK_PLAN ו-CLAUDE.md נכתבו. שמות המחלקות אושרו בכל השכבות (D-50, ‏D-64, ‏D-71). פרטים שעדיין מסומנים P הם הצעות.
- **קוד:** ai-service (שלד, כרטיס 1.7א), שרת מדומה (1.7ג), שלד ה-client. ב-server: סכמת המסד (1.2), טעינת נתוני הדמו (1.3), תשתית ה-Tools (1.4), שני ה-Tools (1.5), החלופות עם `strict` (1.6), ו-`text` עם embeddings של Cohere ודירוג וקטורי (2.1).
- **בקוד של server, Claude Code לא כותב לקבצים (D-84).** הוא מציג קוד להעתקה עם הסבר מלא, והמשתמש מעתיק ומריץ את הפקודות.
- **בקוד של client, Claude Code כותב את הקוד (D-112)**, ומסביר כל קובץ, כל חלק וכל מושג בפירוט רב מאוד.
- **המאגר:** נפתח ב-GitHub (D-49). הקישור בסעיף 2א.

## 4. ההחלטות בקיצור (הפירוט ב-DECISIONS.md)

| נושא | ההחלטה |
|------|---------|
| LLM | Claude Haiku 5.5. מודול אחד ב-Python. תקציב של עד 4 דולר. ‏Gemini חסום בנטפרי |
| מסד | ‏Postgres עם pgvector בכל הסביבות: קונטיינר מקומית, ‏Cloud SQL for PostgreSQL בענן, ומסד `shop_test` לבדיקות האינטגרציה (D-99. מחליף את SQL Server של D-03) |
| קטלוג | ‏Categories, ‏Audiences, ‏Colors, ‏Sizes(SortOrder), ‏Products(+Embedding), ‏ProductVariants(Stock), ‏ProductImages(ColorId NULL), ‏StoreSettings |
| server | ארכיטקטורה נקייה בסגנון Car-Rental: ‏Shop.Domain, ‏Shop.Services, ‏Shop.Infrastructure, ‏Shop.Api. ‏Repository לכל תחום, ו-Services לא מכיר את המסד. ממשקים רק בגבולות. שגיאות כ-ProblemDetails. בלי CQRS (D-41, ‏D-66 עד D-79) |
| מחיר | ברמת המוצר, ומחושב במקום אחד (`IPriceCalculator`). בלי `SalePrice` |
| נתוני דמו | ‏`SeedData.json` עם שמות. נטען כשהמסד ריק, ונכשל על שם לא מוכר |
| עברית חופשית | פרמטרים מובנים, ו-`text` שמדורג במרחק cosine (`<=>` של pgvector, ‏D-114) אחרי `WHERE`. ‏embeddings של Cohere, מ-.NET |
| ערכים חוקיים | ‏Python שולף את ה-facets מ-.NET בכל בקשה, ושם אותם בסוף ה-system. זה לא Tool |
| Tools | ‏`search_products(..., text, strict)` ו-`get_product_details(productId)`, עם `checkedAt` |
| אין התאמה | חלופות בקוד: מידה ±1, מחיר עד 15% ועוד צבע, אחת מכל סוג. ‏`strict`. ההגדרות ב-StoreSettings |
| סכמות | ‏`ITool` עם סכמה כתובה ביד, ‏`/tools/schema`, ובדיקת סנכרון |
| שגיאות | ‏400 חוזר למודל. תקלת מערכת מחזירה הודעה קבועה, והמודל לא רואה אותה |
| גבולות | 5 קריאות ל-Tools, ‏timeout של 5 שניות, כמשתני סביבה של Python. יכוילו |
| פלט | טקסט וכרטיסים מהמסד. המודל מסמן `[P12]`, ו-Python מאמת ומוחק |
| הזרמה | לא. אינדיקציית המתנה מבוססת זמן, בניסוח שתמיד נכון |
| היסטוריה | ‏ChatMessages ב-SQL, ‏10 אחרונות. הסימונים נשמרים כפתרון ל"את זה" |
| משתמשים | אין. אתר פתוח, ו-`UserId` NULL כהכנה |
| בין השירותים | ‏`X-Internal-Key` מ-Secret Manager. ‏IAM הוא השיפור הראשון בעדיפות |
| הגנות עלות | 20 הודעות בדקה לכל IP, ‏500 תווים, עד 2 מופעים, תקרת 4 דולר, והתראות תקציב |
| README | בעברית, עם סעיף "RAG: מתי כן ומתי לא" |

## 5. מה פתוח (הפירוט ב-[OPEN_ITEMS.md](OPEN_ITEMS.md))
- **שלב ב' (D-30):**
  - ai-service (כרטיס 0.2): אושר.
  - client (0.3): הפירוק אושר (D-63, ‏D-64). נשארו שאלות פרטים, ופתיחת כרטיסים מפורטים.
  - server (0.4): הפירוק אושר (D-71 עד D-79). SPEC §4 ו-ARCHITECTURE §4 סודרו לפי ארבעת הפרויקטים. נשארו כרטיסים מפורטים ב-Trello.
- ~~O-01~~ **נסגר ב-D-92** (כרטיס 0.6): תוכן הקטלוג ב-[CATALOG.md](CATALOG.md) וב-`SeedData.json`. נשאר: המשתמש מוסיף את התמונות.
- ~~O-15~~ **נסגר ב-D-98:** ‏Claude Code כותב את הבדיקות ב-server. קוד הייצור נשאר אצל המשתמש (D-84).
- **בדיקות טכניות במהלך העבודה:**
  - ~~O-05~~ **נסגר ב-D-113:** ‏`embed-v4.0`, בממד 1024 (D-86)
  - O-06: האם Haiku עומד בסט ההערכה
  - O-10: אזור בענן

## 6. הצעד הבא: כרטיס 2.2 (חיבור ל-Claude ולולאת ה-Tools)

**כרטיס 2.1 (‏embeddings ודירוג לפי `text`) הושלם** על הענף `card-2.1-text-embeddings`. המשתמש כתב את קוד הייצור, ו-Claude Code כתב את הבדיקות (D-98):
- **Services:** ‏`IEmbeddingService` (‏`EmbedDocumentsAsync`, ‏`EmbedQueryAsync`), ‏`EmbeddingUnavailableException`, ‏`Text` ב-`SearchProductsInput` ובסכמה, ו-`TextRanking` ב-`SearchResultDto` (`applied` / `unavailable`, או חסר). ‏`ProductSearchService` קורא ל-Cohere רק כשיש `text`, ותופס רק את `EmbeddingUnavailableException` (D-115).
- **Infrastructure:**
  - ‏`CohereOptions` ו-`CohereEmbeddingService`: ‏`/v2/embed`, ‏`embed-v4.0`, ‏1024, ‏timeout לכל קריאה (D-118), ולוג בלי המפתח.
  - ‏`SeedDataLoader`: טוען בלי embeddings, ואז בכל עלייה משלים את מה שחסר בקריאה אחת (D-115). ‏`BuildEmbeddingText`: שם, תיאור, קטגוריה וקהל (D-119).
  - ‏`CatalogRepository`: ‏`EF.Property<Vector>(...).CosineDistance(...)` אחרי ה-`WHERE`, ומוצר בלי embedding אחרון (D-114).
- **נתונים:** 30 תיאורים מורחבים ב-`SeedData.json` וב-CATALOG §3א (D-116).
- **ההחלטות:** ‏D-113 (המודל, ההשוואה ב-[EMBEDDINGS_EVAL.md](EMBEDDINGS_EVAL.md)), ‏D-114 (‏`EF.Property<Vector>`, עם ניסוי), ‏D-115 (‏Cohere לא זמין), ‏D-116 (‏`SeedData.json`), ‏D-117 (המפתח), ‏D-118 (‏timeout), ‏D-119 (הטקסט של מוצר).
- **בדיקות:** ‏106 ב-`Shop.Services.Tests`, ‏20 יחידה ו-24 אינטגרציה ב-`Shop.Infrastructure.Tests`. **אף בדיקה לא קוראת ל-Cohere:** ‏`FakeEmbeddingService`, ו-`FakeHttpMessageHandler` עם הכתובת `https://cohere.invalid`.
- **בדיקה ידנית:** אחרי מחיקת המסד וטעינה מחדש, ל-30 המוצרים יש embedding.
- **עוד פתוח:** עדכון `server/CLAUDE.md` ו-`CLAUDE.md` הראשי לפי D-116 ו-D-117 (ממתין לאישור המשתמש).

**כרטיס 2.2:** חיבור ai-service ל-Claude ולולאת ה-Tools. ‏`search_products` מחזיר עכשיו גם `textRanking`, והתיאור שלו כבר אומר למודל מה לעשות כשהערך `unavailable`.

**פקודות** (מתוך `server/`):
- בדיקות יחידה: `dotnet test --filter "Category!=Integration"`.
- בדיקות אינטגרציה: `$env:TEST_CONNECTION_STRING = "Host=localhost;Port=5432;Database=shop_test;Username=shop;Password=<POSTGRES_PASSWORD>"`, ואז `dotnet test --filter "Category=Integration"`.
- סודות מקומיים: `dotnet user-secrets set "INTERNAL_API_KEY" "<value>" --project Shop.Api`, וגם `"Cohere:ApiKey"` (D-117). בלי מפתח Cohere השרת עולה, והחיפוש עובד בלי דירוג (D-115).
- מחיקת המסד המקומי וטעינה מחדש: `docker volume rm ai-shopping-assistant_pgdata`, ואז `docker compose up -d postgres`. לא `down -v`, שמוחק גם את `sqldata`.
- הפקודות של EF (תמיד עם `--project Shop.Infrastructure --startup-project Shop.Api -- --environment Development`): `dotnet ef migrations add <Name> ... --output-dir Data/Migrations` ו-`dotnet ef database update ...`.
- **בדיקה ידנית:**
  - ב-Scalar, בכתובת `http://localhost:5255/scalar`: ‏`POST /tools/{name}` עם הכותרת `X-Internal-Key`. ‏`curl.exe` עם עברית ב-PowerShell 5.1 לא עבד.
  - שינוי ב-`StoreSettings`: דרך `docker compose exec postgres psql -U shop -d shop`, באופן אינטראקטיבי.

**דרך העבודה:** ב-server וב-client, ‏Claude Code מסביר מה הקוד צריך להכיל, **המשתמש כותב**, ו-Claude Code קורא, מריץ build ובדיקות, ומציע תיקונים (D-84). כשהמשתמש מבקש, ‏Claude Code מציג קוד מלא להעתקה. את הבדיקות ב-server כותב Claude Code (D-98).
**מלכודת שחזרה בכרטיסים 1.6 ו-2.1:** ‏Visual Studio מוסיף לפעמים `using System.Drawing;` כשכותבים `Size`, וזה גורם ל-CS0104 (התנגשות עם `Shop.Domain.Entities.Size`).

## 7. רקע שימושי מפרויקטים קודמים של המשתמש
- **focus-flow** (‏github.com/s0583232209/focus-flow): ‏React, ‏FastAPI ו-MongoDB על Cloud Run. דפוסים שאפשר לקחת: סקריפט פריסה עם Secret Manager ואזור me-west1, ‏`/health` שבודק את המסד, שגיאות JSON אחידות, שירות בלי מצב בזיכרון, והערות בעברית בקוד.
- **צ'אטבוט פדגוגי** (הקוד חסוי, התקבל סיכום): ‏RAG סגור בעברית עם Claude. העקרונות שאומצו: המודל אינו גבול אבטחה, Tools לקריאה בלבד, ולידציה של מזהים מול מה שנשלח בפועל, ‏LLM Gateway אחד, ‏truststore בנטפרי, וסינון ב-SQL לפני דירוג. (העיקרון "אין לוג של תוכן שיחות" **לא** אומץ. ראו D-43.)
