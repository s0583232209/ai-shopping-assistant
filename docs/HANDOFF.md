# HANDOFF: נקודת כניסה לכל שיחה חדשה

> קרא את הקובץ הזה **ראשון**. הוא מחליף את "חבילת ההעברה" הישנה (המסמך "חלק ב'" בפרויקט). שם ההצעות וההחלטות מעורבבות, וחלק מההצעות כבר לא רלוונטיות.
> עודכן: כרטיס 3.6 (עיצוב הממשק), על הענף `card-3.6-ui-design` (D-144 עד D-146). הבדיקות, ה-e2e וה-build עוברים. נשאר: commit, ‏PR, פריסה ובדיקה בענן, וסגירת הכרטיס ב-Trello. מכרטיס 3.4: להגיש את הכתובות לנטפרי. הבא: לפי WORK_PLAN, לבחירת המשתמש.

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
- **קוד:** ai-service (שלד, כרטיס 1.7א, ולולאת ה-Tools מול Claude, 2.2). ב-client: מסך הצ'אט ודף הקטלוג (3.1). ב-server: סכמת המסד (1.2), טעינת נתוני הדמו (1.3), תשתית ה-Tools (1.4), שני ה-Tools (1.5), החלופות עם `strict` (1.6), ו-`text` עם embeddings של Cohere ודירוג וקטורי (2.1). בכרטיס 2.4: סימונים, כרטיסי מוצר, ‏`GET /api/products` והיסטוריית שיחה.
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
  - ~~O-06~~ **נסגר ב-D-138:** ‏Haiku 5.5 עומד בסט ההערכה (‏E: ‏30/30, ‏G: ‏19/21)
  - ~~O-10~~ **נסגר ב-D-132:** ‏us-east1

## 6. הצעד הבא: לפי WORK_PLAN (המשתמש בוחר את הכרטיס)

**CI (D-148):** `.github/workflows/ci.yml` מריץ build ובדיקות בשלוש השכבות בכל PR ל-`main` ול-`deployment`. ‏Ruleset ב-GitHub (המשתמש מגדיר) חוסם push ישיר ו-merge בלי CI ירוק. פורסים עם PR מ-`main` ל-`deployment`.

**ריכוז רישום ה-DI (D-147), בלי כרטיס:** ‏`Program.cs` כבר לא רושם שירותים. שכבת Services, ה-Tools ו-`ChatOptions` עברו ל-`AddInfrastructure()`. ‏CORS, הגבלת הקצב, ‏Forwarded Headers ו-`GlobalExceptionHandler` עברו ל-`AddApi()` החדש (‏`Shop.Api/Extensions/ApiServiceExtensions.cs`). **Tool חדש נרשם עכשיו ב-`AddInfrastructure()`.** חריג חד-פעמי ל-D-84: ‏Claude Code כתב את הקוד. ‏build, הבדיקות ובדיקה ידנית ב-docker compose עברו.

**כרטיס 3.6 (עיצוב הממשק) הושלם בקוד** על הענף `card-3.6-ui-design`. ב-client, ‏Claude Code כתב את הקוד ואת הבדיקות (D-112):
- **צבעים (D-145):** מהלוגו של אלעד מערכות (`client/public/assets/image.png`), כמשתני CSS ב-`styles.css`. טורקיז ראשי, מג'נטה ל"אזל מהמלאי", ופס במעבר צבעים בכותרת. גופני מערכת.
- **Markdown (D-144):** `format-text.ts` מפרק את התשובה לבלוקים, שורות וקטעים. `MessageBubble` מציג מודגש ורשימות בלי `innerHTML`.
- **צ'אט:** עיגול מסתובב בבועת ההמתנה, גלילה אוטומטית לתחילת ההודעה האחרונה (`afterRenderEffect`), 4 שאלות לדוגמה עם תווית (`EXAMPLE_QUESTIONS`), כפתור שליחה עם אייקון (`aria-label="שליחה"`), ובטלפון: מתחיל סגור, ונפתח עם שוליים ורקע מטושטש שסוגר בלחיצה (D-146).
- **קטלוג וכרטיס:** תמונות 3:4, מחיר בולט, `.sold-out` עם תווית על התמונה. הסימן ₪ בגופן Arial, כי בגופן המערכת המודגש Windows הציג אותו כאמוג'י.
- **לשונית:** `favicon.svg` (שקית קניות), והכותרת "חנות אופנה | עוזר קניות".
- **בדיקות:** 38 ב-vitest (חדשות: `format-text.spec.ts`, `message-bubble.spec.ts`, שתיים לצ'יפים, ואחת למסך צר). שתי בדיקות ה-e2e עוברות. `ng build` עובר.
- **צילומי מסך:** `before-*` ו-`after-*` ב-`client/e2e/screenshots/`. `after-desktop-sold-out.png` צולם עם תשובה מדומה של `/api/products`, כי בקטלוג אין מוצר שאזל.
- **נשאר:** פריסה ובדיקה בענן, commit, ‏PR, וסגירת הכרטיס ב-Trello.

**כרטיס 3.1 (מסך הצ'אט ודף הקטלוג) הושלם בקוד** על הענף `card-3.1-chat-screen`. ב-client, ‏Claude Code כתב את הקוד ואת הבדיקות (D-112):
- **רכיבים חדשים:** ‏`ProductCard` (תמונה או placeholder, שם, מחיר עם ₪, מידות, צבעים, "אזל מהמלאי"), ‏`MessageBubble` (טקסט ואחריו כרטיסים), ‏`WaitingIndicator` (‏0, ‏3 ו-8 שניות, D-142), ‏`CatalogPage` ו-`CatalogApi`.
- **`ChatPanel`:** קבוע בצד שמאל, נפתח ונסגר עם `toggle()`, מונה תווים `n/500`. ‏`sessionId` וההודעות שעל המסך נשמרים ב-`sessionStorage` (D-141). זו שמירת תצוגה בלבד, ולא קשורה להיסטוריה במסד.
- **`App`:** כותרת "חנות אופנה", קטלוג, וצ'אט מעליו.
- **תמונות:** ‏`01.png` עד `30.png` הומרו ל-JPG בשמות שב-`SeedData.json` (D-142). למוצרים 10, ‏11, ‏21 ו-22 אין תמונה, ומוצג placeholder. ה-seed והמסד לא השתנו.
- **בדיקות:** 24 ב-vitest (‏`ng test --watch=false`, מתוך `client/`). ‏`ng build` עובר.
- **e2e (D-143):** ‏Playwright עם Chrome המקומי. ‏`npm run e2e` מתוך `client/`, מול docker compose שרץ. בדיקה אחת: 429 מוצג כהודעת מערכת. עברה.
- **נשאר:** בדיקה ידנית בדפדפן מול docker compose ובענן, commit, ‏PR, וסגירת הכרטיס ב-Trello.
- **שיפור עתידי:** תמונות לארבעת המוצרים החסרים, ושם לחנות. (הגלילה האוטומטית בוצעה בכרטיס 3.6.)

**כרטיס 3.2 (הגנות עלות ב-server) הושלם בקוד** על הענף `card-3.2-cost-protections`. המשתמש כתב את קוד הייצור (D-84), ו-Claude Code כתב את הבדיקות (D-98):
- **הגבלת קצב (D-140):** מדיניות `chat` ב-`Program.cs`: fixed window, ‏`RateLimit__PermitPerMinute` (ברירת מחדל 20) לכל IP, ‏`QueueLimit = 0`. רק על `ChatController` (`[EnableRateLimiting("chat")]`). ‏`OnRejected` כותב 429 כ-ProblemDetails עם `RATE_LIMITED`. ‏`UseRateLimiter` אחרי `UseCors`, כדי שגם ל-429 יהיו כותרות CORS.
- **ה-IP האמיתי (D-139):** ‏`UseForwardedHeaders` ראשון בצינור, עם `KnownIPNetworks` ו-`KnownProxies` ריקים, ו-`ForwardLimit = 1`. עובד כי הדפדפן פונה ישירות ל-server.
- **אורך הודעה:** ‏`ChatOptions.MaxMessageLength` (500), נבדק ב-`ChatService` אחרי `Trim` ולפני ai-service. ‏`MESSAGE_TOO_LONG` הוא 400.
- **CORS:** כבר היה מכרטיס קודם (D-106).
- **בדיקות:** 133 יחידה ב-server (5 חדשות ב-`ChatServiceTests`).
- **בדיקה ידנית מקומית (עברה), ב-docker compose:**
  - **הגבלת קצב:** 21 בקשות ב-PowerShell עם `sessionId` לא תקין. ההגבלה נספרת לפני ה-Controller, ולכן גם 400 נספר, בלי עלות LLM. התוצאה: 20 פעמים 400, ובפעם ה-21 ‏429.
  - **501 תווים:** 400, בלי קריאה ל-LLM. (בקשה באותה דקה אחרי הלולאה מקבלת 429, כי ההגבלה רצה קודם.)
  - **CORS:** ‏`fetch` מהקונסולה של `https://example.com` נחסם. מ-`http://localhost:4200` מחזיר 200.
  - **מלכודת:** קונטיינר ה-server רץ מ-image ישן, והבדיקות נכשלו. אחרי שינוי קוד: `docker compose up --build -d server`, מהשורש.
  - מקומית כל הבקשות מגיעות מאותה כתובת פנימית של Docker, ולכן ההפרדה בין IPs נבדקת רק בענן.
- **נשאר:** בדיקה בענן אחרי פריסה (מחשב מול טלפון ברשת סלולרית), commit, ‏PR, וסגירת הכרטיס ב-Trello.
- **שיפור עתידי:** מונה משותף בין המופעים, ‏`Retry-After`, ומחיצה לפי ‎/64 ב-IPv6.

**כרטיס 2.5 (פרומפט וסט הערכה) הושלם** על הענף `card-2.5-prompt-eval`. ב-ai-service, ‏Claude Code כתב את הבדיקות ואת כלל הגיל בפרומפט. שאר כללי הפרומפט ותיאור `search_products` ב-server נכתבו על ידי המשתמש:
- **סט ההערכה (D-136):** ‏`ai-service/evals/test_eval.py`, מסומן `eval`, ולא רץ כברירת מחדל. כל שאלה רצה 3 פעמים מול Claude ומול ה-server האמיתי. ‏`RecordingTools` ו-`RecordingLlm` עוטפים את ה-gateways האמיתיים, בלי שינוי בקוד הייצור. הבדיקות הקבועות בכל שאלה: ‏`outcome` ‏ok, כל מחיר בטקסט מופיע בתוצאות ה-Tools או בדברי הלקוח, ואין חיפוש חוזר עם פחות אילוצים.
  - ‏`E-1` עד `E-10`: סט הכיול. ‏`G-1` עד `G-7`: סט הכללה, שלא כוילו עליו, כדי לא להתאים את הפרומפט רק לשאלות הסט.
  - הפונקציות של הבדיקות ב-`evals/eval_checks.py`, עם בדיקות יחידה ב-`tests/test_eval_checks.py`.
  - דוח JSON לכל הרצה ב-`ai-service/eval-output/` (ב-`.gitignore`).
- **הרצה:** מתוך `ai-service/`, עם `BACKEND_URL=http://localhost:5255`, ‏`ANTHROPIC_API_KEY` ו-`INTERNAL_API_KEY` במשתני הסביבה (ה-`.env` נקרא רק על ידי docker compose). ה-server צריך מפתח Cohere, אחרת הדירוג לא זמין. ‏`pytest evals -m eval -k "not test_g"` ל-E, ו-`-k "test_g"` ל-G. ‏`-k "test_e"` לא מתאים, כי הוא תופס גם את שם הקובץ.
- **כללי הפרומפט (D-137):** ‏`strict` ריק כברירת מחדל. חיפוש אחד עם כל האילוצים, ובלי חיפוש חוזר מקל. מילת צבע אחרי שם מוצר היא צבע ("נעלי ספורט לבנות"). גיל של ילד הוא מידה. קהל ילדים רק כשהלקוח מזכיר ילד במפורש.
- **התוצאות (D-138):** ‏Haiku 5.5: ‏E ‏30/30, ‏G ‏19/21. ‏Sonnet 5.5: ‏G ‏21/21, בעלות גבוהה פי 20 בערך. נשארים עם Haiku 5.5. סך עלות ההרצות: כ-0.95$. הפירוט ב-[EVAL_RESULTS.md](EVAL_RESULTS.md).
- **שיפור עתידי:**
  - ‏`tool_failure` הופיע פעמיים בלי שגיאה בלוג של ה-server. כנראה ה-timeout של 5 שניות (`TOOL_TIMEOUT_SECONDS`). לא נחקר.
  - ‏G-6 ("נעליים לבנות לבנות שלי") עמום, ועבר 1 מ-3.
  - למדוד `LLM_EFFORT=low` (D-56), ולהשוות ל-GPT-6 Luna של OpenAI (D-02).

**כרטיס 3.4 (פריסה) הושלם** על הענף `card-3.4-cloud-deploy`. הוקדם לפני 3.1, כדי שנטפרי יאשרו מוקדם. **המערכת רצה בענן מקצה לקצה** (צ'אט עם כרטיסי מוצר):
- **הכתובות (קבועות לעולם, D-133, ‏D-134):**
  - client: ‏`https://client-795999194710.us-east1.run.app`
  - server: ‏`https://server-795999194710.us-east1.run.app` (‏`/health` בודק גם את המסד)
  - ai-service: ‏`https://ai-service-795999194710.us-east1.run.app`
- **איך פורסים:** פותחים PR מ-`main` ל-`deployment`, ועושים merge אחרי שה-CI עבר (D-148). בכל שירות יש טריגר ב-Cloud Build שמריץ את `cloudbuild.yaml` (‏build עם BuildKit, ‏push, ‏deploy), עם `_SERVICE` ומסנן קבצים לתיקייה שלו ול-`cloudbuild.yaml` (D-135).
- **פורטים:** ‏server ‏8080, ‏ai-service ‏8000, ‏client ‏80. משתני הסביבה והסודות של כל שירות ב-D-134.
- **client:** תצורה `cloud` ב-`angular.json` מחליפה את `environment.ts` ב-`environment.cloud.ts`. ברירת המחדל ב-Dockerfile היא `production,cloud`, ו-docker compose מעביר `NG_CONFIGURATION=production`.
- **server:** ‏`/health` עם `AddDbContextCheck` (החבילה בגרסה 10.0.16, לא 11).
- **מלכודות שנפתרו:** ‏Cloud Build בלי BuildKit (`--mount`), ‏`_IMAGE` מקונן שלא הוחלף, פורט שגוי ב-ai-service, משתמש שגוי במחרוזת החיבור, וחוסר הרשאות לחשבון השירות.
- **נשאר:** להגיש לנטפרי את הכתובות של client ושל server.
- **שיפור עתידי:** ‏`/health` של ai-service לא בודק את החיבור ל-server או ל-Anthropic.

**כרטיס 3.3 (תשתית GCP) הושלם** על הענף `card-3.3-gcp-infra`. הוקדם, כדי שאישור נטפרי לא יעכב את הבדיקות בענן. הכול בקונסולה, בלי gcloud (D-132):
- **פרויקט:** ‏`ai-shopping-assistant-517516`, מקושר לחשבון החיוב הקיים. הופעלו ה-APIs של Cloud Run, ‏Cloud SQL Admin, ‏Secret Manager, ‏Artifact Registry ו-Cloud Build.
- **Cloud SQL:** ‏PostgreSQL 16, ‏Enterprise, ‏`db-f1-micro`, ‏SSD מינימלי, בלי גיבויים, עם Deletion protection. ה-connection name הוא `ai-shopping-assistant-517516:us-east1:ai-shopping-assistant-db`. מסד `shop`. ‏Public IP בלי Authorized networks, ובלי Private IP. ‏pgvector עובד: המיגרציה רצה בענן בעליית ה-server.
- **אזור:** ‏`us-east1` (סוגר את O-10). החלטנו על us-central1, אבל המופע נוצר ב-us-east1, והוחלט להשאיר אותו שם. שלושת השירותים ייפרסו באותו אזור.
- **Secret Manager:** ‏`anthropic-api-key`, ‏`cohere-api-key`, ‏`internal-api-key` (חדש, לא זה שב-`.env`) ו-`sql-connection-string` (‏`Host=/cloudsql/<connection name>;Database=shop;Username=shop;Password=...`).
- **תקציב:** ‏10$ לחודש על הפרויקט, עם התראות ב-50% וב-90%. תקרה של 4$ ב-Anthropic.
- **לכרטיס 3.4:** בוצע. ראו למעלה.

**כרטיס 2.4 (סימונים, כרטיסי מוצר והיסטוריה) הושלם** על הענף `card-2.4-markers-cards-history`:
- **ai-service (Claude Code כתב):**
  - `markers.py` (חדש): ‏`MARKER`, ‏`MarkerResult` ו-`extract_products(text, allowed_ids)`.
  - `chat_loop.py`: ‏`collect_product_ids` (מ-`matches`, מ-`alternatives` ומ-`productId`), ו-`allowed_ids` שמתאפס בכל בקשה. תוצאת `is_error` לא תורמת מזהים (D-130). מזהה מההיסטוריה בלי קריאה ל-Tool לא מקבל כרטיס.
- **server (המשתמש כתב, D-84):**
  - `ImageSelector` ו-`ProductCardBuilder` (‏`BuildAsync` לפי סדר ה-ids, ו-`BuildCatalogAsync`).
  - `GetByIdsAsync` ו-`GetAllAsync` (לפי `Id`) ב-`CatalogRepository`, ו-`ProductsController` (‏`GET /api/products`).
  - `IChatHistoryRepository` ו-`ChatHistoryRepository`: מיון לפי `CreatedAt` ואז `Id`, ‏`Take`, ו-`Reverse`.
  - `ChatOptions.HistoryLimit` דרך `IOptions`, עם החבילה `Microsoft.Extensions.Options` ב-Services (D-128). המספר חייב להיות זוגי וחיובי (D-129).
  - `ChatService` המלא: היסטוריה, שמירה גם כש-`outcome` אינו `ok` (D-35), ואין שמירה ב-503.
  - תיקון: `HistoryMessageDto.Message` שונה ל-`Content` (D-131).
- **בדיקות (Claude Code כתב, D-98):** ‏86 ב-pytest. ‏128 יחידה ב-server (‏`ImageSelectorTests`, ‏`ProductCardBuilderTests`, ‏`ChatServiceTests` ו-`FakeChatHistoryRepository`). ‏32 אינטגרציה (‏`ChatHistoryRepositoryTests`, ו-`GetByIdsAsync`/`GetAllAsync`).
- **מלכודת שתוקנה:** שתי מחלקות עם `IClassFixture<TestDatabaseFixture>` רצו במקביל, ומחקו וזרעו את `shop_test` באותו זמן. עכשיו יש `DatabaseCollection` אחת עם fixture משותף. **כל מחלקת אינטגרציה חדשה מקבלת `[Collection(DatabaseCollection.Name)]`.**
- **בדיקה ידנית ב-docker:** טקסט נקי עם כרטיסים במחיר מהמסד, היסטוריה עם `[P..]` במסד, ו"יש את זה בכחול?" בודק מלאי מחדש למוצר הנכון. גם: `tool_failure` נשמר (נבדק עם `INTERNAL_API_KEY` שגוי ל-ai-service בלבד), ב-503 לא נשמר דבר, ו-`GET /api/products` עובד.
- **שיפור עתידי (D-130):** לאחד את חישוב המידות והצבעים שבמלאי, שכתוב גם ב-`ToMatch` וגם ב-`ToCard`.


**כרטיס 2.2 (חיבור ל-Claude ולולאת ה-Tools) הושלם** על הענף `card-2.2-claude-loop`. ב-ai-service, ‏Claude Code כתב את הקוד ואת הבדיקות:
- **`config.py`:** כל שדה עם `Field(validation_alias="<ENV_NAME>")` (D-123). נוספו `ANTHROPIC_API_KEY`, ‏`BACKEND_URL`, ‏`LLM_*` (מודל, ‏max_tokens, ‏effort, ‏timeout, מחירים), ‏`MAX_TOOL_CALLS` ו-`TOOL_TIMEOUT_SECONDS`.
- **`tools_gateway.py`:** ‏`ToolsGateway` מול `/tools/*` של ה-server. הסכמות נשמרות במטמון אחרי הצלחה, וה-facets נשלפים בכל בקשה. ‏200 מחזיר תוצאה, ‏400 מחזיר `is_error`, וכל השאר זורק `ToolSystemError`.
- **`llm_gateway.py`:** ‏`LlmGateway` מופשט ו-`AnthropicGateway` (‏`AsyncAnthropic`, ‏`output_config.effort`). ‏`raw_content` חוזר בלי שינוי. ‏`create_gateway` לפי `LLM_PROVIDER`, ו-`estimate_cost_usd`.
- **`prompt_builder.py`:** הכללים הקבועים (P-15) ועוד כללי הכיול (D-125), ובסוף הערכים החוקיים מה-facets.
- **`chat_loop.py`:** הלולאה, עם מגבלת `MAX_TOOL_CALLS` (‏`limit_reached`, ‏D-121), ולוג "chat summary" עם טוקנים ועלות.
- **`tls.py`:** הקשר SSL אחד, ‏truststore בלי `VERIFY_X509_STRICT`, בגלל תעודות השורש הישנות של נטפרי (D-124).
- **docker compose:** ‏ai-service תלוי ב-server, ולא להפך. השרת המדומה נמחק (D-122).
- **בדיקות:** 60 ב-pytest, עם `FakeLlm`, ‏`FakeToolsGateway` ו-`httpx2.MockTransport`. אף בדיקה לא קוראת ל-Anthropic.
- **בדיקה ידנית ב-docker:** "אני מחפשת נעלי ספורט לבנות במידה 38 עד 300 ש"ח". החיפוש הראשון נכון (נשים, לבן, 38, עד 300), והתשובה אומרת שלבן במידה 38 אזל ומפרטת את המידות הזמינות. עלות של כ-0.003$ לשאלה.
- **ההחלטות:** ‏D-121 עד D-125.

**כרטיס 2.3 (שגיאות וגבולות בלולאה) הושלם** על הענף `card-2.3-loop-errors`:
- **`chat_loop.py`:** ‏`ToolSystemError` ב-`get_schemas` או ב-`get_facets` מחזיר `tool_failure`, והמודל לא נקרא בכלל. ב-`call` הוא מחזיר `tool_failure`, והמודל לא נקרא שוב. ‏`stop_reason` שהוא `max_tokens` או `refusal` מחזיר `llm_incomplete`, ונבדק לפני הבקשות ל-Tools. כל עצירה עוברת דרך `_stop()`, שרושם את שורת הסיכום.
- **`messages.py`:** ‏`TOOL_FAILURE` ו-`LLM_INCOMPLETE` (הנוסח ב-D-126).
- **זמנים (D-127):** ‏`LLM_MAX_RETRIES=1` (חדש) ו-`LLM_TIMEOUT_SECONDS=20`. סבב אחד מגיע לכ-40 שניות לכל היותר.
- **בדיקות (69 ב-pytest):** כשל ב-call, ב-facets ובסכמות, ‏`max_tokens` ו-`refusal` (גם אחרי סבב Tools), שורת הסיכום, 500 ב-`test_api` (D-54), וההגדרות של לקוח Anthropic.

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
