<div dir="rtl">

# עוזר קניות חכם לחנות אופנה

עוזר קניות בעברית חופשית לחנות אופנה. הלקוח כותב, למשל, "אני מחפשת נעלי ספורט לבנות במידה 38 עד 300 ש"ח". העוזר עונה רק לפי המלאי והמחירים שבמסד ברגע השאלה, ממליץ על מוצרים מתאימים, וכשאין התאמה הוא אומר את זה ומציע חלופות אמיתיות.

| | |
|---|---|
| **האפליקציה בענן** | https://client-795999194710.us-east1.run.app |
| **ה-API** | https://server-795999194710.us-east1.run.app (‏`/health` בודק גם את המסד) |
| **המאגר** | https://github.com/s0583232209/ai-shopping-assistant |
| **טכנולוגיות** | ‏Angular 22, ‏.NET 10 (C#), ‏Python 3.14 (FastAPI), ‏PostgreSQL 16 + pgvector, ‏Claude Haiku 5.5, ‏Cohere embeddings, ‏Google Cloud Run + Cloud SQL |

![המסך הראשי: קטלוג, וצ'אט שמציע חלופות לשאלה מהמטלה](client/e2e/screenshots/after-desktop-answer.png)

### 🎬 סרטון: הפרויקט בכמה דקות

מצגת קצרה שמסבירה את הבעיה, הארכיטקטורה, זרימת הבקשה, החלופות, הבדיקות והפריסה.

- **[לצפייה בסרטון (docs/VIDEO.webm)](docs/VIDEO.webm)**
- [גרסת ה-HTML של המצגת (docs/VIDEO.html)](docs/VIDEO.html): להורדה ופתיחה בדפדפן. המצגת מתקדמת לבד.

---

## תוכן העניינים

1. [הבעיה](#1-הבעיה)
2. [הפתרון במבט אחד](#2-הפתרון-במבט-אחד)
3. [איך מריצים](#3-איך-מריצים)
4. [ארכיטקטורה](#4-ארכיטקטורה)
5. [זרימה של בקשה, צעד אחר צעד](#5-זרימה-של-בקשה-צעד-אחר-צעד)
6. [כשאין התאמה: חלופות בקוד](#6-כשאין-התאמה-חלופות-בקוד)
7. [שאלת המשך, היסטוריה וסימוני מוצרים](#7-שאלת-המשך-היסטוריה-וסימוני-מוצרים)
8. [טיפול בשגיאות](#8-טיפול-בשגיאות)
9. [RAG: מתי כן ומתי לא](#9-rag-מתי-כן-ומתי-לא)
10. [מודל הנתונים](#10-מודל-הנתונים)
11. [ה-server (.NET): שכבות ומחלקות](#11-ה-server-net-שכבות-ומחלקות)
12. [ה-ai-service (Python): הלולאה מול Claude](#12-ה-ai-service-python-הלולאה-מול-claude)
13. [ה-client (Angular)](#13-ה-client-angular)
14. [אבטחה והגנות עלות](#14-אבטחה-והגנות-עלות)
15. [לוגים](#15-לוגים)
16. [בדיקות וסט ההערכה](#16-בדיקות-וסט-ההערכה)
17. [פריסה, CI וענן](#17-פריסה-ci-וענן)
18. [ההחלטות המרכזיות, ומה נפסל](#18-ההחלטות-המרכזיות-ומה-נפסל)
19. [שיטת העבודה](#19-שיטת-העבודה)
20. [מה לא הספקתי](#20-מה-לא-הספקתי)
21. [מה הייתי משפרת](#21-מה-הייתי-משפרת)
22. [מפת המסמכים](#22-מפת-המסמכים)

> **מוסכמות במסמך:** מזהים כמו **D-11** מפנים להחלטה ב-[docs/DECISIONS.md](docs/DECISIONS.md), שם יש לכל החלטה נימוק מלא ומה נפסל. התוויות בתרשימים באנגלית, כדי שהכיוון מימין לשמאל לא ישבש אותם.

---

## 1. הבעיה

מטלת הבית (Fullstack & AI) ביקשה מערכת קטנה שעובדת מקצה לקצה ומשתמשת ב-AI:
- עוזר קניות לחנות אופנה בסגנון Next.
- הלקוח שואל בעברית חופשית.
- העוזר עונה **רק לפי מלאי ומחירים אמיתיים**, ממליץ על פריטים מתאימים, ו**מתנהג בהיגיון גם כשאין מה להציע**.
- את הקטלוג (מוצרים, מידות, צבעים ומלאי) יוצרים בעצמנו.
- ממשק Angular, שירות AI ב-Python שמתחבר ל-LLM, צד שרת ב-.NET שבו ממומשים ה-Tools של המודל, מסד SQL, והרצה ב-GCP.

**למה זה קשה יותר ממה שנראה:**

| הסיכון | מה יכול לקרות | איך הפתרון מונע אותו |
|---|---|---|
| המודל ממציא מחיר או מלאי | "יש בלבן במידה 38 ב-250 ש"ח", כשאין | מחיר ומלאי מגיעים רק מ-Tool שרץ על המסד באותה שאלה. כרטיסי המוצר נבנים ב-.NET מהמסד, ולא מהטקסט של המודל (D-01, ‏D-15) |
| המודל ממליץ על מוצר שלא קיים | כרטיס למוצר מומצא | המודל מסמן מוצרים כ-`[P12]`, וקוד בודק שכל מזהה חזר מ-Tool באותה שאלה. מזהה אחר נמחק (D-15) |
| אין התאמה | "אין" בלי כלום, או המלצה על משהו לא קשור | ה-server מחשב חלופות בקוד, אחת מכל סוג: מידה סמוכה, מחיר קצת מעל התקציב, צבע אחר. קטגוריה וקהל לא משתנים אף פעם (D-11) |
| עברית חופשית | "לבנות" זה צבע או "בשביל בנות"? "בגיל 8" זה מידה? | המודל ממפה לפרמטרים מובנים מתוך רשימת ערכים חוקיים, ו-.NET מאמת כל ערך מול המסד. כללי הפרומפט כוילו מול סט הערכה (D-137) |
| "יש את זה בכחול?" | לאיזה מוצר הלקוח מתכוון? | ההיסטוריה נשמרת עם סימוני המוצרים, והמודל בודק שוב את המלאי (D-17) |
| עלות | בוט פתוח לכל העולם מול LLM בתשלום | הגבלת קצב, אורך הודעה, תקרת הוצאה, מודל זול שנמדד שהוא מספיק (D-20, ‏D-138) |

**העיקרון שמוביל את כל המערכת: המודל אינו גבול אבטחה.** כל מה שאסור צריך להיות בלתי אפשרי בקוד, ולא רק כתוב בפרומפט (D-01).

> **מה בכוונה לא נבנה: החנות עצמה.** האתר מציג קטלוג ועוזר קניות, אבל אין בו עגלת קניות, קופה, תשלום, הזמנות או הרשמה. זו החלטה שקיבלתי מראש. בזמן המוגבל של המטלה בחרתי להשקיע את כל הזמן בלב שלה: עוזר AI שעונה רק לפי נתונים אמיתיים, ומתנהג נכון גם כשאין התאמה, כשהלקוח מתנסח בעמימות, כשכלי נכשל וכשמישהו מנסה לנצל אותו.
>
> עגלה וקופה הן פיצ'רים מוכרים, שלא היו מלמדים הרבה על היכולת שהמטלה בודקת. עוזר AI שאפשר לסמוך עליו דורש עבודה שקל לפספס: אימות של כל מחיר ומוצר, חלופות שמחושבות בקוד, טיפול בכל סוג כשל, הגנות עלות, סט הערכה שמודד את המודל, ופריסה מלאה עם CI. העדפתי מעט פיצ'רים שעובדים עד הסוף על פני הרבה פיצ'רים חלקיים (**עומק לפני רוחב**, סעיף [19.6](#196-עומק-לפני-רוחב)).
>
> המבנה מוכן להרחבה. הקטלוג, המלאי והמחיר כבר במסד ובשכבת Services, ומחיר מחושב במקום אחד (`IPriceCalculator`), כך שעגלה תשתמש באותו חישוב. העמודה `UserId` כבר קיימת בהיסטוריית השיחות כהכנה למשתמשים (D-18).

---

## 2. הפתרון במבט אחד

<div dir="ltr">

```mermaid
flowchart LR
    U["Customer (browser)"] --> NG["Angular<br/>catalog + chat panel"]
    NG -- "POST /api/chat" --> NET[".NET server<br/>validation, history,<br/>tools, product cards"]
    NET -- "POST /chat" --> PY["Python ai-service<br/>prompt + tool loop"]
    PY -- "tools: search / details" --> NET
    PY --> LLM["Claude Haiku 5.5"]
    NET --> DB[("PostgreSQL + pgvector<br/>catalog, stock, history")]
    NET --> CO["Cohere<br/>embeddings"]
```

</div>

- **Angular** מציג קטלוג של 30 מוצרים וחלון צ'אט. הוא מדבר רק עם ה-server.
- **‏.NET (server)** הוא נקודת הכניסה היחידה ובעל הנתונים: מאמת, שומר היסטוריה, מממש את ה-Tools, מחשב חלופות, בונה כרטיסי מוצר מהמסד.
- **‏Python (ai-service)** מנהל את השיחה מול Claude: בונה פרומפט, מריץ את לולאת ה-Tools, ומאמת את סימוני המוצרים. **אין לו גישה למסד**, רק דרך ה-Tools של .NET.
- **‏Claude Haiku 5.5** מבין את העברית, מחליט איזה Tool להפעיל ועם אילו פרמטרים, ומנסח את התשובה.
- **‏Cohere** מחשב embeddings, לדירוג לפי משמעות של תיאור חופשי כמו "לחתונה".

**מה כדאי לנסות באתר** (ארבע השאלות האלה מופיעות גם ככפתורים כשהצ'אט ריק):

| שאלה | מה היא מדגימה |
|---|---|
| נעלי ספורט לבנות במידה 38 עד 300 ש"ח | אין התאמה מדויקת. המשפט הראשון אומר את זה, ומוצעות שלוש חלופות: מידה סמוכה, מחיר מעל התקציב, צבע אחר |
| שמלה לחתונה | אין עמודה "אירוע" במסד. הדירוג לפי משמעות (embeddings) |
| מעיל לילד בן 8 | גיל של ילד מתורגם למידה 8, והקהל לילדים |
| מה יש לגברים בכחול? | חיפוש פתוח לפי קהל וצבע |
| (אחרי תשובה) יש את זה בכחול? | שאלת המשך: המודל מבין לאיזה מוצר הכוונה, ובודק שוב את המלאי |
| מה מזג האוויר מחר? | מחוץ לתחום: תשובה מנומסת בלי קריאה ל-Tool |
| ולא שקל יותר | אילוץ שהלקוח התעקש עליו (`strict`), ולכן החלופה של "מחיר מעל התקציב" לא מוצעת |

| טלפון: הקטלוג | טלפון: צ'אט | מחשב: אינדיקציית המתנה |
|---|---|---|
| ![](client/e2e/screenshots/after-mobile-catalog.png) | ![](client/e2e/screenshots/after-mobile-answer.png) | ![](client/e2e/screenshots/after-desktop-waiting.png) |

---

## 3. איך מריצים

### 3.1 בענן
פותחים את https://client-795999194710.us-east1.run.app. אין הרשמה (D-18).
> הבקשה הראשונה אחרי זמן ללא תנועה יכולה לקחת כמה שניות, כי השירותים ב-Cloud Run יורדים ל-0 מופעים כדי לא לשלם כשאין שימוש.

### 3.2 מקומית, בפקודה אחת (docker compose)

**דרישות:** ‏Docker, ומפתחות API ל-Anthropic ול-Cohere (Cohere אופציונלי: בלעדיו הכול עובד, רק בלי דירוג לפי משמעות, D-115).

<div dir="ltr">

```bash
git clone https://github.com/s0583232209/ai-shopping-assistant.git
cd ai-shopping-assistant
cp .env.example .env          # fill POSTGRES_PASSWORD, INTERNAL_API_KEY, ANTHROPIC_API_KEY, COHERE_API_KEY
touch certs/netfree-ca.crt    # empty file if you are not behind NetFree (see below)
docker compose up --build
```

</div>

| שירות | כתובת מקומית |
|---|---|
| האתר (client) | http://localhost:4200 |
| ה-server | http://localhost:5255 (‏`/health`, ‏`/api/products`, ‏Scalar ב-`/scalar` בסביבת Development) |
| ai-service | http://localhost:8000 (‏`/health`) |
| PostgreSQL | ‏`localhost:5432`, משתמש `shop`, מסד `shop` |

בעלייה הראשונה ה-server מריץ מיגרציות, טוען את 30 המוצרים מ-`SeedData.json`, ומחשב להם embeddings ב-Cohere (D-07, ‏D-115).

**נטפרי:** המחשב שעליו פותח הפרויקט נמצא מאחורי נטפרי. הבנייה משתמשת ב-`certs/netfree-ca.crt` (לא במאגר) כ-Docker secret. מי שלא מאחורי נטפרי יוצר קובץ ריק, והשלב מדולג. **בדיקת התעודות לא כובתה בשום שכבה** (D-124).

**משתני סביבה עיקריים** (הרשימה המלאה ב-[SPEC §8](docs/SPEC.md)):

| שירות | משתנה | ברירת מחדל | תפקיד |
|---|---|---|---|
| server | `ConnectionStrings__Default` | — | מחרוזת החיבור |
| server | `INTERNAL_API_KEY` | — | המפתח בין השירותים. בלעדיו השרת לא עולה (D-95) |
| server | `Cohere__ApiKey` | — | embeddings. בלעדיו השרת עולה, בלי דירוג (D-115) |
| server | `Chat__HistoryLimit` | 10 | כמה הודעות אחרונות נשלחות למודל (D-17) |
| server | `Chat__MaxMessageLength` | 500 | אורך הודעה מקסימלי (D-20) |
| server | `RateLimit__PermitPerMinute` | 20 | הודעות בדקה לכל IP (D-140) |
| server | `AiService__TimeoutSeconds` | 60 | כמה מחכים ל-ai-service (D-108) |
| ai-service | `LLM_MODEL` | `claude-haiku-5-5` | החלפת מודל בלי שינוי קוד (D-02) |
| ai-service | `MAX_TOOL_CALLS` | 5 | קריאות ל-Tools בשאלה אחת (D-14) |
| ai-service | `TOOL_TIMEOUT_SECONDS` | 5 | timeout לכל קריאה ל-Tool (D-14) |
| ai-service | `LLM_TIMEOUT_SECONDS` / `LLM_MAX_RETRIES` | 20 / 1 | גבולות הקריאה ל-Claude (D-127) |

**ההגדרות העסקיות לא נמצאות כאן.** אחוז המחיר של החלופות, צעד המידה ומספר החלופות לכל סוג נמצאים בטבלה `StoreSettings` במסד. מנהל חנות משנה שורה, בלי פריסה (D-11, ‏D-14).

### 3.3 פיתוח בלי docker (כל שכבה לחוד)

<div dir="ltr">

```bash
# Database only
docker compose up -d postgres

# server (from server/) - secrets are kept outside the repo with user-secrets (D-90, D-95, D-117)
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=shop;Username=shop;Password=<pwd>" --project Shop.Api
dotnet user-secrets set "INTERNAL_API_KEY" "<same as .env>" --project Shop.Api
dotnet user-secrets set "Cohere:ApiKey" "<key>" --project Shop.Api
dotnet run --project Shop.Api

# ai-service (from ai-service/)
python -m venv .venv
.venv/Scripts/pip install -r requirements-dev.txt
# set BACKEND_URL=http://localhost:5255, INTERNAL_API_KEY, ANTHROPIC_API_KEY
.venv/Scripts/uvicorn app.main:app --port 8000

# client (from client/)
npm ci
npx ng serve        # http://localhost:4200
```

</div>

### 3.4 הרצת הבדיקות

<div dir="ltr">

```bash
# server: unit tests (no database)
cd server && dotnet test --filter "Category!=Integration"

# server: integration tests against Postgres (separate shop_test database)
$env:TEST_CONNECTION_STRING = "Host=localhost;Port=5432;Database=shop_test;Username=shop;Password=<pwd>"
dotnet test --filter "Category=Integration"

# ai-service: unit tests with a fake LLM (eval is skipped by default)
cd ai-service && pytest

# ai-service: evaluation set against the real Claude and the real server (costs money, ~6 cents)
pytest evals -m eval

# client: unit tests, and e2e with Playwright against a running docker compose
cd client && npx ng test --watch=false
npm run e2e
```

</div>

---

## 4. ארכיטקטורה

### 4.1 הרכיבים ומי אחראי על מה
*(D-01, ‏D-09, ‏D-19)*

<div dir="ltr">

```mermaid
flowchart LR
    subgraph Browser
        NG["Angular SPA, RTL<br/>catalog page +<br/>chat panel"]
    end

    subgraph DotNet[".NET server (public)"]
        CHAT["/api/chat<br/>validation, rate limit,<br/>history, product cards"]
        PRODUCTS["/api/products<br/>catalog cards"]
        TOOLS["/tools/*<br/>schema, facets,<br/>search_products, get_product_details"]
        KEYMW["InternalKeyMiddleware"]
    end

    subgraph Py["Python ai-service"]
        LOOP["/chat<br/>prompt + tool loop<br/>+ marker validation"]
        GW["LlmGateway"]
    end

    DB[("PostgreSQL 16 + pgvector<br/>catalog, settings,<br/>chat history, vectors")]
    CLAUDE["Anthropic API<br/>Claude Haiku 5.5"]
    COHERE["Cohere API<br/>embed-v4.0"]

    NG -- "POST /api/chat + X-Request-Id" --> CHAT
    NG -- "GET /api/products" --> PRODUCTS
    PRODUCTS --> DB
    CHAT -- "POST /chat + X-Internal-Key + X-Request-Id" --> LOOP
    LOOP -- "GET schema / facets<br/>POST tools + X-Internal-Key" --> KEYMW --> TOOLS
    LOOP --> GW --> CLAUDE
    CHAT --> DB
    TOOLS --> DB
    TOOLS -- "query embedding" --> COHERE
```

</div>

| רכיב | אחראי על | לא באחריותו |
|---|---|---|
| Angular | דף קטלוג, חלון צ'אט, כרטיסי מוצר, אינדיקציית המתנה, `sessionId` | שום לוגיקה עסקית. לא פונה ל-Python |
| ‏.NET | ולידציה, הגבלת קצב, היסטוריה, מימוש ה-Tools, חלופות, embeddings, בניית כרטיסים מהמסד, SQL | קריאה ל-LLM |
| Python | פרומפט, לולאת Tools, טיפול בשגיאות, אימות ומחיקת סימוני מוצרים | גישה ל-SQL, שמירת מצב בין בקשות |
| PostgreSQL | קטלוג, וריאנטים ומלאי, תמונות, הגדרות, היסטוריה, וקטורים | — |

**כיוון התלות (D-122):** ה-ai-service תלוי ב-server, ולא להפך. זו חנות: אפשר לקנות גם בלי עוזר. כש-ai-service לא זמין, הקטלוג עובד, והצ'אט מחזיר הודעה מסודרת (503).

### 4.2 פריסה ב-GCP
*(D-132 עד D-135)*

<div dir="ltr">

```mermaid
flowchart TB
    U["User browser"]

    subgraph GCP["Google Cloud project (region us-east1)"]
        FE["Cloud Run: client<br/>nginx + Angular build"]
        API["Cloud Run: server (.NET)<br/>public, max 2 instances"]
        AI["Cloud Run: ai-service (Python)<br/>key-protected, max 1 instance"]
        SQL[("Cloud SQL for PostgreSQL 16<br/>pgvector, db-f1-micro")]
        SM["Secret Manager<br/>anthropic / cohere / internal key / sql conn"]
        CB["Cloud Build<br/>cloudbuild.yaml, BuildKit"]
        BUD["Budget $10/month<br/>alerts 50% / 90%"]
    end

    GH["GitHub<br/>PR main -> deployment"]
    ANT["Anthropic API<br/>spend cap $4"]
    COH["Cohere API"]

    U --> FE
    U -- "XHR /api/chat, /api/products" --> API
    API -- "X-Internal-Key" --> AI
    AI -- "X-Internal-Key" --> API
    API -- "unix socket /cloudsql" --> SQL
    AI --> ANT
    API --> COH
    SM -. "env vars" .-> API
    SM -. "env vars" .-> AI
    GH -- "trigger per service" --> CB
    CB -- "build, push, deploy" --> FE
    CB --> API
    CB --> AI
```

</div>

- **אזור אחד** לכל השירותים ולמסד: אין תעבורה בין אזורים. נבחר אזור בארה"ב, כי בכל שאלה ai-service קורא ל-Anthropic כמה פעמים, וה-server קורא ל-Cohere. הדפדפן בישראל קורא פעם אחת לכל הודעה (D-132).
- **מינימום 0 מופעים** בכל שירות: לא משלמים כשאין תנועה. ל-server עד 2 מופעים, מה שמדגים גדילה אופקית ותוחם עלות (D-20, ‏D-134).

### 4.3 מבנה המאגר

<div dir="ltr">

```
ai-shopping-assistant/
  client/                  Angular 22 (standalone components, signals)
    src/app/               App, CatalogPage, ChatPanel, MessageBubble, ProductCard,
                           WaitingIndicator, CatalogApi, ChatApi, formatText, errorMessageFor
    e2e/                   Playwright tests + screenshots
    public/assets/products product images
  server/                  .NET 10, clean architecture (4 projects)
    Shop.Domain/           entities only, no EF
    Shop.Services/         business logic, Tools, DTOs, interfaces
    Shop.Infrastructure/   EF Core, repositories, Cohere + ai-service clients, seed data
    Shop.Api/              controllers, middleware, error handler, Program.cs
    Shop.Services.Tests/   xUnit with hand-written fakes
    Shop.Infrastructure.Tests/  xUnit against Postgres (integration)
  ai-service/              Python 3.14, FastAPI, async
    app/                   main, config, chat_loop, llm_gateway, tools_gateway,
                           prompt_builder, markers, messages, security, log_setup, tls
    tests/                 pytest with FakeLlm and FakeToolsGateway
    evals/                 evaluation set against the real LLM (marked eval)
  docs/                    SPEC, API, ARCHITECTURE, DECISIONS, ... (see section 23)
  .github/workflows/ci.yml build and tests of all three layers on every PR
  cloudbuild.yaml          one build file for the three Cloud Run services
  docker-compose.yml       local run: postgres, server, ai-service, client
  CLAUDE.md                working rules for Claude Code (+ one per layer)
```

</div>

---

## 5. זרימה של בקשה, צעד אחר צעד

### 5.1 תרשים רצף: השאלה מהמטלה
*(D-09, ‏D-10, ‏D-12, ‏D-15, ‏D-17, ‏D-47)*

<div dir="ltr">

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant NG as Angular
    participant API as .NET /api/chat
    participant DB as PostgreSQL
    participant PY as Python /chat
    participant T as .NET /tools
    participant CO as Cohere
    participant LLM as Claude Haiku 5.5

    U->>NG: "white sneakers size 38 up to 300" (Hebrew)
    NG->>NG: show waiting indicator
    NG->>API: POST /api/chat {sessionId, message} + X-Request-Id
    API->>API: rate limit (20/min/IP), length <= 500
    API->>DB: last 10 ChatMessages of the session
    API->>PY: POST /chat {history, message} + X-Internal-Key + X-Request-Id
    opt first request since startup
        PY->>T: GET /tools/schema
        T-->>PY: tool definitions (cached in memory)
    end
    PY->>T: GET /tools/facets
    T->>DB: names from 4 lookup tables
    T-->>PY: categories, audiences, colors, sizes
    PY->>PY: system prompt = fixed rules + valid values at the end
    PY->>LLM: messages + tools (round 1)
    LLM-->>PY: tool_use search_products {category, audience, color, size, maxPrice}
    PY->>T: POST /tools/search_products
    T->>T: resolve names to ids (400 on unknown value)
    opt text parameter present
        T->>CO: embed query text
        CO-->>T: vector
    end
    T->>DB: one query: WHERE filters + stock > 0, ORDER BY distance or price
    T-->>PY: {matches, alternatives, checkedAt}
    PY->>PY: allowed_ids += product ids in the result
    PY->>LLM: tool_result (round 2)
    LLM-->>PY: Hebrew text with markers [P1] [P2]
    PY->>PY: keep only allowed markers, strip them for the customer
    PY-->>API: {reply, replyWithMarkers, productIds, outcome: ok}
    API->>DB: save user message + replyWithMarkers
    API->>DB: load products for cards (price via IPriceCalculator)
    API-->>NG: {reply, products}
    NG-->>U: text + product cards
```

</div>

### 5.2 מה עובר בכל שלב, בדוגמה אמיתית

**1. הדפדפן שולח ל-server** (‏`POST /api/chat`, עם `X-Request-Id` חדש):
<div dir="ltr">

```json
{ "sessionId": "8f1c2e3a-...", "message": "אני מחפשת נעלי ספורט לבנות במידה 38 עד 300 ש\"ח" }
```

</div>

**2. ה-server בודק ושולח ל-ai-service** את 10 ההודעות האחרונות של השיחה ואת ההודעה החדשה. בהיסטוריה, תשובות העוזר שמורות עם הסימונים:
<div dir="ltr">

```json
{ "history": [ { "role": "user", "content": "..." }, { "role": "assistant", "content": "... [P1] ..." } ],
  "message": "אני מחפשת נעלי ספורט לבנות במידה 38 עד 300 ש\"ח" }
```

</div>

**3. ai-service בונה פרומפט:** כללים קבועים (באנגלית, כי המודל עוקב אחריהם בדיוק רב יותר, והוא עונה בעברית), ובסוף רשימות הערכים החוקיים שנשלפו עכשיו מהמסד (`GET /tools/facets`). כך המודל לא מנחש ערכים, ושינוי במסד משפיע מיד (D-09).

**4. Claude מחליט להפעיל Tool:**
<div dir="ltr">

```json
{ "name": "search_products",
  "input": { "category": "נעלי ספורט", "audience": "נשים", "color": "לבן", "size": "38", "maxPrice": 300 } }
```

</div>
"לבנות" הובן כצבע ולא כ"בשביל בנות", ו"אני מחפשת" הובן כקהל נשים. שני הכללים נוספו לפרומפט אחרי שסט ההערכה תפס את הטעויות (D-137).

**5. ה-server מריץ שאילתה אחת.** במוצר 1 ("נעל ריצה קלה", ‏279 ₪) לבן במידה 38 אזל, ומוצר 2 עולה 329. לכן אין התאמה, והקוד מחשב חלופות:
<div dir="ltr">

```json
{
  "matches": [],
  "alternatives": [
    { "productId": 1, "name": "נעל ריצה קלה", "price": 279, "reason": "SIZE_NEARBY", "sizes": ["37", "39"] },
    { "productId": 2, "name": "נעל אימון מרופדת", "price": 329, "reason": "PRICE_ABOVE_MAX", "overBy": 29 },
    { "productId": 3, "name": "נעל הליכה יומיומית", "price": 199, "reason": "OTHER_COLOR", "colors": ["בז'", "שחור"] }
  ],
  "checkedAt": "2026-12-13T20:12:05Z"
}
```

</div>

**6. Claude מנסח תשובה עם סימונים:** "לא מצאתי נעלי ספורט לבנות במידה 38 במחיר עד 300 ש"ח. מה כן נמצא כחלופות: **נעל ריצה קלה** [P1] במחיר 279 ש"ח, לבנה, במידות 37 ו-39..."

**7. ai-service מאמת את הסימונים:** כל מזהה חייב להופיע בתוצאות ה-Tools של השאלה הזו (1, 2, 3). הוא מחזיר שלושה דברים:
<div dir="ltr">

```json
{ "reply": "<clean text, no markers>", "replyWithMarkers": "<text with valid markers only>",
  "productIds": [1, 2, 3], "outcome": "ok" }
```

</div>

**8. ה-server שומר ובונה כרטיסים:** שומר את השאלה ואת `replyWithMarkers` בהיסטוריה, טוען את מוצרים 1, 2, 3 מהמסד, ובונה כרטיסים עם מחיר מהמקום האחד שמחשב מחיר (`IPriceCalculator`), תמונה ומידות וצבעים שבמלאי. **המחיר בכרטיס לא עבר דרך המודל בכלל.**

**9. הדפדפן מקבל טקסט נקי וכרטיסים**, ומציג אותם בבועה של העוזר.

**עלות השאלה הזו:** כ-0.1 עד 0.3 סנט, לפי מספר הסבבים. בכל שאלה נרשמים בלוג הטוקנים והעלות המשוערת.

### 5.3 טעינת דף הקטלוג (בלי AI)

<div dir="ltr">

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant NG as Angular CatalogPage
    participant API as .NET /api/products
    participant DB as PostgreSQL

    U->>NG: open site
    NG->>API: GET /api/products
    API->>DB: ProductCardBuilder.BuildCatalogAsync()
    API->>API: same card builder as chat (price via IPriceCalculator)
    API-->>NG: ProductCard[]
    NG-->>U: grid of product cards
    Note over NG,API: no LLM and no ai-service involved
```

</div>

הקטלוג והצ'אט משתמשים **באותו רכיב** `ProductCard` ב-Angular, ובאותה מחלקה `ProductCardBuilder` ב-.NET. כך מבצע עתידי ישתנה במקום אחד, ויופיע גם בקטלוג וגם בצ'אט (D-15, ‏D-76).

### 5.4 עליית ה-server וטעינת נתוני הדמו

<div dir="ltr">

```mermaid
sequenceDiagram
    autonumber
    participant APP as .NET startup
    participant L as SeedDataLoader
    participant DB as PostgreSQL
    participant CO as Cohere

    APP->>L: RunAsync()
    L->>DB: apply EF Core migrations
    L->>DB: any Products?
    alt database empty
        L->>L: read SeedData.json (embedded in the dll, names not ids)
        L->>L: map names to entities, fail on unknown name
        L->>CO: embed all product texts (one batch)
        CO-->>L: vectors (or NULL + warning if Cohere fails)
        L->>DB: one SaveChangesAsync = one transaction
    end
    L->>DB: products with NULL embedding?
    opt some missing
        L->>CO: embed them now
        L->>DB: save
    end
```

</div>

---

## 6. כשאין התאמה: חלופות בקוד

זו הדרישה המפורשת השנייה במטלה ("מתנהג בצורה הגיונית גם כשאין מה להציע"). ההחלטה: **החלופות מחושבות תמיד בקוד, ב-.NET, ולא על ידי המודל** (D-11).

<div dir="ltr">

```mermaid
flowchart TD
    A["SearchAsync(query)"] --> B{"matches found?"}
    B -- yes --> R1["return matches, alternatives = []"]
    B -- no --> C["load StoreSettings:<br/>tolerance %, size step, per type"]
    C --> D{"size given AND<br/>'size' not in strict?"}
    D -- yes --> D1["same filters, size SortOrder within +-step,<br/>stock > 0 -> SIZE_NEARBY"]
    D -- no --> E
    D1 --> E{"maxPrice given AND<br/>'price' not in strict?"}
    E -- yes --> E1["same filters, maxPrice < price <= maxPrice * 1.15<br/>-> PRICE_ABOVE_MAX (overBy)"]
    E -- no --> F
    E1 --> F{"color given AND<br/>'color' not in strict?"}
    F -- yes --> F1["same filters, other color, stock > 0<br/>-> OTHER_COLOR"]
    F -- no --> G
    F1 --> G["return matches = [], up to 1 alternative per reason"]
```

</div>

**הכללים:**
- כל חלופה מרפה **תנאי אחד בלבד**. כל שאר המסננים נשארים.
- **קטגוריה וקהל לא מורפים אף פעם.** מי שביקש נעלי נשים לא יקבל חולצת גברים.
- מלאי גדול מ-0 נדרש תמיד.
- עד **אחת מכל סוג**, כלומר עד 3 חלופות. רק הלקוח יודע על מה קל לו יותר לוותר, ולכן מוצגים כל הסוגים ולא נבחר "הכי טוב" בכלל שרירותי.
- **`strict`:** מה שהלקוח התעקש עליו ("ולא שקל יותר") המודל שם ב-`strict`, והקוד לא מרפה אותו. ‏.NET מאמת שהערכים חוקיים (`size`, ‏`price`, ‏`color`).
- **המספרים במסד** (`StoreSettings`): `AlternativePriceTolerancePercent=15`, ‏`AlternativeSizeStep=1`, ‏`AlternativesPerType=1`. הם נקראים מהמסד בכל חיפוש בלי התאמות, כך ששינוי נכנס לתוקף מיד (D-101, ‏D-103).
- **המידות בטווחי `SortOrder` נפרדים עם פער** (נעליים 1–18, ביגוד מבוגרים 101–105, ילדים 201–205). לכן "מידה ±1" אף פעם לא מציעה מידת ילדים למבוגר, בלי שורת קוד מיוחדת.

**איך זה בנוי בקוד, ולמה:** `AlternativesFinder` (בשכבת הלוגיקה) לא מכיר את המסד. הוא רק בונה `ProductQuery` חדש לכל סוג הרפיה, ו-`ICatalogRepository.SearchAsync` מריץ אותו. כך כל הלוגיקה נבדקת בבדיקות יחידה בלי מסד (D-74).

<div dir="ltr">

```mermaid
sequenceDiagram
    autonumber
    participant T as SearchProductsTool
    participant S as ProductSearchService
    participant A as AlternativesFinder
    participant ST as SettingsService
    participant R as ICatalogRepository

    T->>S: SearchAsync(input)
    S->>R: SearchAsync(query)
    R-->>S: [] (no matches)
    S->>A: FindAsync(query, requested, strict)
    A->>ST: GetAlternativeSettingsAsync()
    A->>R: SearchAsync(query with nearby SizeIds)
    A->>R: SearchAsync(query with MinPriceExclusive=300, MaxPrice=345)
    A->>R: SearchAsync(query with ExcludeColorId=requested)
    Note over A,R: AlternativesFinder only builds queries.<br/>Only the repository talks to the database.
    A-->>S: up to 1 per reason, skipping reasons in strict
    S-->>T: {matches: [], alternatives, checkedAt}
```

</div>

**נפסל:** ‏Tool נפרד `suggest_alternatives` (סבב נוסף, והתנהגות שלא מובטחת), והמודל מרפה בעצמו (לא צפוי, וקשה לבדוק). סט ההערכה גם הראה שכשהמודל "עוזר" בעצמו, הוא מחפש שוב בלי האילוצים ומציע נעל ב-329 ללקוחה שכתבה "ולא שקל יותר". לכן נוסף לפרומפט כלל: חיפוש אחד עם כל האילוצים, והחלופות שחזרו הן התשובה (D-137).

---

## 7. שאלת המשך, היסטוריה וסימוני מוצרים

### 7.1 סימוני מוצרים `[P<id>]`
*(D-15, ‏D-17)*

המודל כותב סימון אחרי כל מוצר שהוא מזכיר: "נעל ריצה קלה [P1]". ‏`markers.extract_products(text, allowed_ids)` ב-Python:
- מוצא את כל הסימונים.
- משאיר רק מזהים ש**הופיעו בתוצאות ה-Tools של אותה שאלה** (`allowed_ids` מתאפס בכל בקשה).
- מחזיר שלושה ערכים: טקסט נקי ללקוח, טקסט עם הסימונים התקינים בלבד להיסטוריה, ורשימת מזהים לכרטיסים (בלי כפילויות, לפי סדר ההופעה).

**למה כך, ולא JSON שהמודל מייצר:**
- המחיר בכרטיס לא עובר דרך המודל, ולכן הוא תמיד אמיתי. אם המודל טעה במחיר בטקסט, הכרטיס חושף את זה.
- המודל לא יכול להציג כרטיס של מוצר שלא חזר מ-Tool.
- טעות בפורמט הסימון מורידה כרטיס אחד, ולא את כל התשובה. ב-JSON, גרשיים כמו ב-ש"ח בתוך מחרוזת הם נקודת כשל, וטעות אחת מפילה הכול.

### 7.2 "יש את זה בכחול?"

<div dir="ltr">

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant API as .NET
    participant DB as PostgreSQL
    participant PY as Python
    participant LLM as Claude
    participant T as .NET /tools

    U->>API: "do you have it in blue?" (Hebrew)
    API->>DB: last 10 messages
    Note over API,DB: previous answer stored as<br/>"... light running shoe [P1] ..."
    API->>PY: history (with markers) + message
    PY->>LLM: history + message + tools
    Note over LLM: "it" = product 1 (from the marker).<br/>Rule: earlier prices and stock may be stale.
    LLM-->>PY: tool_use get_product_details {productId: 1}
    PY->>T: POST /tools/get_product_details
    T->>DB: product + variants (live stock)
    T-->>PY: {variants, checkedAt}
    PY->>LLM: tool_result
    LLM-->>PY: "no blue, available in white and pink" (Hebrew) [P1]
```

</div>

- **ההיסטוריה ב-SQL, דרך .NET.** ‏ai-service לא שומר שום מצב בין בקשות, כי מופעים ב-Cloud Run מתחלפים ונרדמים (D-12, ‏D-17).
- **הדפדפן לא שולח היסטוריה.** אחרת אפשר לזייף "תשובות קודמות" של העוזר (prompt injection).
- **הסימונים נשמרים בהיסטוריה** כדי שהמודל ידע מה "זה". הם נמחקים רק בתשובה לדפדפן.
- **כלל בפרומפט:** מחיר ומלאי בתשובות קודמות עלולים להיות לא עדכניים. לפני תשובה על זמינות או מחיר, קוראים שוב ל-Tool. ומזהה מההיסטוריה בלי קריאה ל-Tool בשאלה הנוכחית **לא מקבל כרטיס**.
- **מספר ההודעות** (`Chat__HistoryLimit`, ‏10) חייב להיות זוגי. השרת לא עולה עם ערך אי-זוגי, כי אז ההיסטוריה הייתה מתחילה בתשובה בלי השאלה שלה (D-129).
- **בדפדפן:** ‏`sessionId` וההודעות שעל המסך נשמרים ב-`sessionStorage`. רענון לא מוחק את השיחה, ולשונית חדשה מתחילה שיחה חדשה (D-141).

---

## 8. טיפול בשגיאות

**שני סוגי שגיאות, ולכל אחד טיפול הפוך** (D-13):

| סוג | דוגמה | מה קורה |
|---|---|---|
| **שגיאה שהמודל יכול לתקן** | צבע "בורדו" שלא קיים | ‏.NET מחזיר 400 עם קוד, שדה ורשימת ערכים מותרים. ‏Python מעביר את זה למודל כ-`tool_result` עם `is_error: true`. המודל מתקן, או מסביר ללקוח מה יש |
| **תקלת מערכת** | המסד לא זמין, 5xx, ‏timeout, ‏401 | המודל **לא** רואה את התקלה ולא נקרא שוב. ‏Python עוצר ומחזיר הודעה קבועה מהקוד. כשאין נתון, המודל לא מנחש |

<div dir="ltr">

```mermaid
sequenceDiagram
    autonumber
    participant LLM as Claude
    participant PY as Python ChatLoop
    participant T as .NET /tools

    LLM-->>PY: tool_use search_products {color: "burgundy"}
    PY->>T: POST /tools/search_products
    T-->>PY: 400 {error: INVALID_VALUE, field: color, allowed: [...]}
    PY->>LLM: tool_result is_error=true + error body
    alt the model can map to a valid value
        LLM-->>PY: tool_use search_products {color: valid value}
    else the value really does not exist
        LLM-->>PY: Hebrew: "no burgundy, the colors we have are ..."
    end
    Note over PY,T: on 5xx / 401 / timeout instead:<br/>ToolSystemError, loop stops,<br/>fixed message, model NOT called again
```

</div>

**כל התוצאות האפשריות של שאלה:**

| מצב | איפה נתפס | מה הלקוח רואה |
|---|---|---|
| `outcome: ok` | — | תשובה וכרטיסים |
| `outcome: tool_failure` | Python | "לא הצלחתי לבדוק את המלאי כרגע, נסו שוב מאוחר יותר." |
| `outcome: limit_reached` (יותר מ-5 קריאות ל-Tools) | Python | הודעה קבועה (D-14) |
| `outcome: llm_incomplete` (המודל נעצר ב-`max_tokens` או `refusal`) | Python | "לא הצלחתי להשלים את התשובה. נסו לנסח את השאלה שוב." (D-55) |
| 400 `MESSAGE_TOO_LONG` | ‏.NET, לפני ai-service | "ההודעה ארוכה מדי (עד 500 תווים)." |
| 429 `RATE_LIMITED` | ‏.NET, לפני ה-Controller | "נשלחו הרבה הודעות בזמן קצר. נסו שוב בעוד דקה." |
| 503 `AI_UNAVAILABLE` (ai-service לא זמין, או כשל מול Anthropic) | ‏.NET | "העוזר לא זמין כרגע. נסו שוב בעוד רגע." |

- הודעות שגיאה מוצגות בצ'אט כהודעת מערכת, ולא כאילו הן תשובה של העוזר (D-34).
- גם כשה-`outcome` אינו `ok`, השאלה וההודעה הקבועה נשמרות בהיסטוריה, כי ההיסטוריה משקפת את מה שהלקוח ראה (D-35).
- כל שגיאה מה-server היא `ProblemDetails` (התקן של ASP.NET Core), עם שדות החוזה (`error`, ‏`field`, ‏`allowed`) ברמה העליונה (D-73).
- **כש-Cohere לא זמין** החיפוש לא נכשל: הוא מחזיר את התוצאות המסוננות לפי מחיר, עם `textRanking: "unavailable"`, והמודל אומר ללקוח שהתוצאות לא ממוינות לפי התיאור. שירות משני לא חוסם את העיקר (D-115).

**הזמנים (D-108, ‏D-118, ‏D-127):** ‏Cohere ‏3 שניות לשאלה, ‏Tool ‏5 שניות, ‏Claude ‏20 שניות עם ניסיון חוזר אחד, וה-server מחכה ל-ai-service 60 שניות. כל גבול קצר מזה שמעליו, כדי שכשל ייתפס בשכבה שיודעת לתת הודעה ברורה.

---

## 9. RAG: מתי כן ומתי לא

<div dir="ltr">

```mermaid
flowchart LR
    Q["Customer question"] --> SPLIT{"What kind of data<br/>does the answer need?"}
    SPLIT -- "free description<br/>'something for a wedding'" --> RAG["Semantic ranking<br/>cosine distance on<br/>product embeddings"]
    SPLIT -- "stock, price, size, color<br/>(live data)" --> TOOL["SQL via tools<br/>at question time<br/>NEVER from vectors or old text"]
    RAG --> FILTER["same SQL query:<br/>WHERE filters first,<br/>then ORDER BY distance"]
    TOOL --> FILTER
    FILTER --> ANS["Answer grounded only in<br/>tool results + checkedAt"]
```

</div>

**1. במה RAG עוזר?**
בשאלות על **משמעות**, שאין להן עמודה במסד: "משהו לחתונה", "לריצה בחורף", "בגד חגיגי". מילים כאלה לא יופיעו מילה במילה בתיאור, ובעברית חיפוש מילולי נכשל גם בגלל תחיליות ונטיות. embedding של השאלה מול embedding של כל מוצר (שם, תיאור, קטגוריה וקהל) מוצא את המוצרים הקרובים במשמעות. אצלנו: ‏`embed-v4.0` של Cohere בממד 1024, נבחר אחרי השוואה על הקטלוג האמיתי ([EMBEDDINGS_EVAL.md](docs/EMBEDDINGS_EVAL.md), ‏D-113).

**2. במה אסור להשתמש בו?**
בכל נתון **חי ומדויק**: מלאי, מחיר, מידה וצבע זמינים. וקטור הוא צילום של טקסט מרגע החישוב. הוא לא יודע שמידה 38 אזלה לפני דקה, ודמיון סמנטי לא מבטיח עמידה בתנאי קשיח ("עד 300"). לכן:
- צבעים ומידות **לא נכנסים** לטקסט של ה-embedding, כי הם משתנים לפי מלאי ועלולים לסתור אותו (D-119).
- הם מסוננים ב-`WHERE`, בשאילתה שרצה ברגע השאלה, וכל תוצאה מגיעה עם `checkedAt`.
- גם טקסט ישן בהיסטוריה לא נחשב מקור: לפני תשובה על מחיר או מלאי קוראים שוב ל-Tool.

**3. איזה תהליך עוברת בקשה עם RAG?**
1. המודל מזהה בשאלה חלק חופשי, ושולח אותו בפרמטר `text`, לצד הפרמטרים המובנים (קטגוריה, קהל, צבע, מידה, מחיר).
2. ‏.NET מאמת את הפרמטרים המובנים מול המסד.
3. ‏.NET שולח את `text` ל-Cohere (‏`input_type: search_query`) ומקבל וקטור.
4. **שאילתה אחת:** קודם `WHERE` עם כל הסינונים ומלאי גדול מ-0, ורק אחר כך `ORDER BY embedding <=> query` (מרחק cosine של pgvector), ו-`LIMIT`. הסינון לפני הדירוג מבטיח שלא תחזור תוצאה "דומה" שלא עומדת בתנאים.
5. התוצאות חוזרות למודל עם `textRanking: "applied"` ו-`checkedAt`. המודל מנסח תשובה רק מהן.

**למה זה לא RAG "קלאסי":** אין כאן אחזור של קטעי מסמכים לתוך הפרומפט. האחזור הסמנטי הוא **דירוג בתוך Tool**, והמודל מקבל ממנו רשומות מובנות מהמסד. זה היישום הנכון לקטלוג, שבו האמת היא טבלאות ולא טקסט.

**איפה RAG קלאסי כן מתאים, כשיפור עתידי:** מידע החנות, כמו מדיניות משלוחים והחזרות ומדריך מידות. זה טקסט שמשתנה לעתים רחוקות. התשתית כבר קיימת: שירות embeddings כללי, ו-Tool חדש בשם `search_store_info` הוא מחלקה אחת ב-.NET (D-08).

### איך הדירוג ממומש ב-EF Core בלי לשבור את השכבות (D-114)

**הבעיה:** לאותו וקטור יש טיפוס אחר בכל שכבה.
- **ב-Domain** ‏`Product.Embedding` הוא `float[]`, מערך רגיל של C#. ‏Domain לא מפנה לשום חבילה, ולא יודע שיש Postgres (D-81).
- **במסד** העמודה היא `vector(1024)`, ו-EF מכיר אותה כטיפוס `Vector` של החבילה Pgvector.
- **הפונקציה `CosineDistance`**, ש-EF מתרגם לאופרטור `<=>` של pgvector, עובדת רק על `Vector`, ולא על `float[]`.

**הפתרון:** שורה אחת ב-`CatalogRepository`, ב-Infrastructure:

<div dir="ltr">

```csharp
var queryVector = new Vector(query.QueryVector);
ordered = products
    .OrderBy(p => p.Embedding == null)   // products without an embedding go last
    .ThenBy(p => EF.Property<Vector>(p, nameof(Product.Embedding)).CosineDistance(queryVector))
    .ThenBy(p => p.Id);
```

</div>

- ‏`EF.Property<Vector>(p, "Embedding")` אומר ל-EF: "בתוך השאילתה הזו, קרא את העמודה `Embedding` כ-`Vector`". ‏Domain לא משתנה.
- ‏EF מתרגם את זה ל-SQL הזה, שרץ כולו בתוך Postgres:

<div dir="ltr">

```sql
SELECT ... FROM "Products"
WHERE <category, audience, size, color, price, stock > 0>   -- filter first
ORDER BY "Embedding" IS NULL, "Embedding" <=> @q, "Id"       -- then rank by similarity
LIMIT @limit
```

</div>

- הטיפוס `Vector` מופיע רק ב-Infrastructure: ב-Repository הזה, ובהגדרת העמודה ב-`ProductConfiguration`.
- **איך נבדק:** שש דרכים לכתוב את הדירוג, כל אחת עם `ToQueryString()`, שמציג את ה-SQL ש-EF מייצר, והרצה על Postgres אמיתי עם וקטורים שנבנו ביד. הסדר שחזר נכון: הקרוב, האמצעי, הרחוק, ואחרון המוצר בלי embedding.

**מה נפסל, ולמה:**

| אפשרות | מה הבעיה |
|---|---|
| **‏`FromSql`:** כתיבת הדירוג ב-SQL ביד, והוספת הסינונים ב-LINQ אחריו | ‏EF עוטף את ה-SQL שנכתב ביד כשאילתה פנימית, וה-`Where` רץ **אחרי ה-`LIMIT`**. **דוגמה:** הלקוחה מחפשת "נעליים קלילות". חמשת המוצרים הכי דומים לטקסט הם חולצות ושמלות. אחרי ה-`LIMIT 5`, הסינון לנעליים משאיר **אפס תוצאות**, למרות שיש נעליים מתאימות במלאי. כדי לתקן היה צריך לשכפל את כל הסינונים ב-SQL |
| **‏`Vector` ב-Domain:** לשנות את `Product.Embedding` ל-`Vector` | עובד, אבל Domain היה צריך הפניה לחבילת Pgvector, ו"יודע" שיש Postgres. החלפת מסד הייתה משנה גם את Domain (D-74, ‏D-81) |

---

## 10. מודל הנתונים

*(D-04, ‏D-05, ‏D-17, ‏D-86 עד D-89)*

<div dir="ltr">

```mermaid
erDiagram
    Categories ||--o{ Products : has
    Audiences  ||--o{ Products : has
    Products   ||--o{ ProductVariants : has
    Sizes      ||--o{ ProductVariants : has
    Colors     ||--o{ ProductVariants : has
    Products   ||--o{ ProductImages : has
    Colors     |o--o{ ProductImages : "optional color"

    Categories {
        int Id PK
        string Name UK "max 20"
    }
    Audiences {
        int Id PK
        string Name UK
    }
    Colors {
        int Id PK
        string Name UK
    }
    Sizes {
        int Id PK
        string Name UK
        int SortOrder UK "gaps between groups"
    }
    Products {
        int Id PK
        string Name "max 100"
        string Description "max 500"
        decimal Price "numeric(10,2)"
        int CategoryId FK
        int AudienceId FK
        vector Embedding "vector(1024), nullable"
    }
    ProductVariants {
        int Id PK
        int ProductId FK
        int SizeId FK
        int ColorId FK
        int Stock "CHECK >= 0"
    }
    ProductImages {
        int Id PK
        int ProductId FK
        int ColorId FK "NULL = general image"
        string Url
    }
    StoreSettings {
        string Key PK
        string Value
    }
    ChatMessages {
        bigint Id PK
        uuid SessionId "indexed"
        int UserId "NULL, future users"
        string Role "user or assistant"
        string Content "assistant: with validated markers"
        datetime CreatedAt
    }
```

</div>

| החלטה | למה | נפסל |
|---|---|---|
| **מלאי ברמת וריאנט** (מוצר + מידה + צבע), עם `UNIQUE(ProductId, SizeId, ColorId)` | המלאי שייך לשילוב, לא לדגם. "לבן במידה 38 אזל" חייב להיות שורה | טבלה שטוחה. מידה וצבע כטקסט (אין שלמות נתונים, ו-±1 שביר) |
| **טבלאות עזר עם מפתחות זרים** | אי אפשר "לבן" ו"לבנה" במקביל. ‏.NET מאמת כל פרמטר מול הטבלאות | נורמליזציה מלאה (מותגים, חומרים): רוחב בלי תועלת |
| **`Sizes.SortOrder`** | מאפשר "מידה ±1" גם ל-S/M/L, ומפריד בין קבוצות המידות | עמודת `SizeGroup` |
| **מחיר ברמת המוצר**, `numeric(10,2)` | פשוט, וכך עובדות רוב חנויות האופנה. `double` לא מדויק לכסף | מחיר לכל וריאנט. `SalePrice` מראש |
| **`ProductImages` כטבלה**, עם `UNIQUE(ProductId, ColorId) NULLS NOT DISTINCT` | תמונה לכל צבע תתווסף בלי שינוי סכמה. המסד אוכף תמונה כללית אחת | עמודת `ImageUrl` |
| **Cascade רק מהמוצר לחלקים שלו**, ‏Restrict מטבלאות העזר | מחיקה בטעות של "לבן" תיכשל, ולא תמחק מלאי בשקט | Cascade בכל מקום |
| **`ChatMessages` בלי קשר לקטלוג** | הסימונים `[P12]` הם טקסט. ‏`Id` הוא `bigint`, כי זו הטבלה היחידה שגדלה בלי גבול | — |
| **`UserId` NULL** | הכנה להרשמה עתידית, בלי לשנות סכמה | הסרה |
| **`StoreSettings`** (מפתח-ערך) | הגדרות עסקיות שמנהל חנות משנה בלי פריסה | קובץ הגדרות |

**הקטלוג** ([docs/CATALOG.md](docs/CATALOG.md)): 30 מוצרים בעברית, 4 קטגוריות (נעלי ספורט, חולצות, שמלות, מעילים), 3 קהלים, 7 צבעים, ומקרי קצה מכוונים: מוצר שאזל בלבן במידה 38 וזמין ב-37 וב-39, מוצר במחיר 329 מול תקרה של 300, ושמלות לנשים בלבד. התיאורים כוללים במכוון אירוע ועונה, בשביל הדירוג הסמנטי. הנתונים נטענים מ-`SeedData.json`, שכתוב עם **שמות** ולא מזהים, והטוען נכשל על שם לא מוכר (D-07).

---

## 11. ה-server (.NET): שכבות ומחלקות

### 11.1 ארבעה פרויקטים, והקומפיילר אוכף את השכבות
*(D-41, ‏D-66, ‏D-67, ‏D-74)*

<div dir="ltr">

```mermaid
flowchart LR
    API["Shop.Api<br/>Controllers, Middleware,<br/>GlobalExceptionHandler, Program.cs"]
    SVC["Shop.Services<br/>logic, Tools, DTOs,<br/>interfaces (repositories, clients)"]
    DOM["Shop.Domain<br/>entities only"]
    INF["Shop.Infrastructure<br/>EF Core, repositories,<br/>Cohere + ai-service clients"]
    DB[("PostgreSQL")]
    EXT["Cohere / ai-service"]

    API --> SVC
    API -- "DI registration only" --> INF
    SVC --> DOM
    INF --> SVC
    INF --> DOM
    INF --> DB
    INF --> EXT
```

</div>

- החצים הם הפניות בין פרויקטים. **אין חץ מ-Services ל-Infrastructure**, ולכן הקומפיילר לא מאפשר לשכבת הלוגיקה להשתמש ב-EF. היא לא יודעת אם מתחתיה Postgres, ‏SQL Server או קובץ JSON.
- **היפוך תלות:** הממשקים (`ICatalogRepository` וכו') מוגדרים ב-Services, ו-Infrastructure מממש אותם.
- **ההוכחה שזה עובד:** באמצע הפרויקט המסד הוחלף מ-SQL Server ל-PostgreSQL (בגלל אישור של נטפרי לאימג'). **רק שכבה אחת השתנתה.** ‏Domain ו-Services לא נגעו (D-80, ‏D-99).
- **Domain טהור:** ישויות C# רגילות, בלי attributes של EF. כל המיפוי ב-`IEntityTypeConfiguration` לכל ישות ב-Infrastructure (D-66, ‏D-83).
- **ממשקי ה-Repository לא חושפים מושגים של מסד:** בלי `IQueryable`, ‏`Expression` או SQL. שאילתת חיפוש אחת, `SearchAsync(ProductQuery)`, כש-`ProductQuery` הוא אובייקט פשוט (D-74).
- **Repository לכל תחום**, לא לכל טבלה: קטלוג, היסטוריה, הגדרות (D-41). בלי CQRS: "המערכת כמעט רק קוראת. ‏CQRS היה מוסיף שכבת הפניה בלי תועלת" (D-68).

### 11.2 שכבת הלוגיקה (Shop.Services)

<div dir="ltr">

```mermaid
classDiagram
    direction LR

    class ChatService {
        +HandleAsync(ChatRequestDto, requestId) ChatResponseDto
    }
    class ProductCardBuilder {
        +BuildAsync(productIds) List~ProductCardDto~
        +BuildCatalogAsync() List~ProductCardDto~
    }
    class ToolRegistry {
        +GetSchemas() List~ToolSchemaDto~
        +ExecuteAsync(name, JsonElement) object
    }
    class ITool {
        <<interface>>
        +Name string
        +Description string
        +InputSchema object
        +InputType Type
        +ExecuteAsync(JsonElement) object
    }
    class SearchProductsTool
    class GetProductDetailsTool
    class ProductSearchService {
        +SearchAsync(SearchProductsInput) SearchResultDto
    }
    class AlternativesFinder {
        +FindAsync(ProductQuery, requested, strict) List~AlternativeDto~
    }
    class CatalogValueResolver {
        +ResolveCategoryIdAsync(name) int
        +ResolveAudienceIdAsync(name) int
        +ResolveColorIdAsync(name) int
        +ResolveSizeAsync(name) Size
    }
    class FacetsService {
        +GetAsync() FacetsDto
    }
    class SettingsService {
        +GetAlternativeSettingsAsync() AlternativeSettings
    }
    class IPriceCalculator {
        <<interface>>
        +GetDisplayPrice(Product) decimal
    }
    class PriceCalculator
    class ImageSelector {
        +Select(images, colorId) string
    }
    class ICatalogRepository {
        <<interface>>
        +GetLookupsAsync() CatalogLookups
        +SearchAsync(ProductQuery) List~Product~
        +GetDetailsAsync(id) Product
        +GetByIdsAsync(ids) List~Product~
        +GetAllAsync() List~Product~
    }
    class IChatHistoryRepository {
        <<interface>>
        +GetRecentAsync(sessionId, count) List~ChatMessage~
        +AddAsync(userMessage, assistantMessage)
    }
    class ISettingsRepository {
        <<interface>>
        +GetAllAsync() List~StoreSetting~
    }
    class IEmbeddingService {
        <<interface>>
        +EmbedDocumentsAsync(texts) List~float[]~
        +EmbedQueryAsync(text) float[]
    }
    class IAiServiceClient {
        <<interface>>
        +ChatAsync(history, message, requestId) AiChatResultDto
    }

    ChatService --> IChatHistoryRepository
    ChatService --> IAiServiceClient
    ChatService --> ProductCardBuilder
    ProductCardBuilder --> ICatalogRepository
    ProductCardBuilder --> IPriceCalculator
    ProductCardBuilder --> ImageSelector
    ToolRegistry o-- ITool
    SearchProductsTool ..|> ITool
    GetProductDetailsTool ..|> ITool
    SearchProductsTool --> ProductSearchService
    GetProductDetailsTool --> ICatalogRepository
    GetProductDetailsTool --> IPriceCalculator
    ProductSearchService --> CatalogValueResolver
    ProductSearchService --> IEmbeddingService
    ProductSearchService --> ICatalogRepository
    ProductSearchService --> AlternativesFinder
    ProductSearchService --> IPriceCalculator
    AlternativesFinder --> SettingsService
    AlternativesFinder --> CatalogValueResolver
    AlternativesFinder --> ICatalogRepository
    CatalogValueResolver --> ICatalogRepository
    FacetsService --> ICatalogRepository
    SettingsService --> ISettingsRepository
    PriceCalculator ..|> IPriceCalculator
```

</div>

| מחלקה | התפקיד במשפט אחד |
|---|---|
| `ChatService` | מאמת את ההודעה, טוען היסטוריה, קורא ל-ai-service, שומר, ובונה כרטיסים |
| `ProductCardBuilder` | **המקום היחיד** שבונה כרטיסי מוצר, לצ'אט ולקטלוג |
| `IPriceCalculator` | **המקום היחיד** שמחשב מחיר מוצג. כל מחיר שיוצא מה-server עובר דרכו (D-06) |
| `ToolRegistry` | מקבל `IEnumerable<ITool>` מה-DI, מחזיר סכמות ומריץ Tool לפי שם |
| `ITool` | שם, תיאור, סכמה כתובה ביד, טיפוס הקלט (לבדיקת הסנכרון), והרצה (D-12) |
| `SearchProductsTool` / `GetProductDetailsTool` | שני ה-Tools, לקריאה בלבד |
| `ProductSearchService` | מתרגם שמות למזהים, מחשב embedding ל-`text`, מריץ חיפוש, ומבקש חלופות כשאין התאמות |
| `AlternativesFinder` | מחליט מה להרפות, ובונה `ProductQuery` לכל סוג. לא מכיר את המסד |
| `CatalogValueResolver` | שם ← מזהה. ערך לא מוכר זורק `ToolValidationException` עם רשימת הערכים המותרים |
| `FacetsService` | הערכים החוקיים לפרומפט, ממוינים בסדר קבוע (`StringComparer.Ordinal`) |
| `SettingsService` | קורא את `StoreSettings` |
| `ImageSelector` | תמונה בצבע המבוקש אם יש, אחרת הכללית, אחרת מחרוזת ריקה (placeholder ב-client) |

**ממשקים רק בגבולות (D-72):** מול המסד (Repositories), מול שירות חיצוני (Cohere, ‏ai-service), כשיש כמה מימושים (`ITool`), ובמקום האחד למחיר (נקודת ההרחבה למבצעים). שאר המחלקות רגילות. "הבדיקות מחליפות את מה שמעבר לגבול, ולא את הלוגיקה עצמה".

### 11.3 Infrastructure ו-Api: מי מממש את הגבולות ומי מקבל את הבקשות

שכבת Services (סעיף 11.2) לא יודעת שיש מסד או HTTP. היא מכירה רק ממשקים. המקטע הזה מראה את שתי השכבות שמסביבה:
- **Infrastructure** מממשת את הממשקים בפועל: שאילתות ל-Postgres, וקריאות ל-Cohere ול-ai-service.
- **Api** מקבלת את בקשות ה-HTTP, ומעבירה כל אחת לשירות אחד ב-Services.

<div dir="ltr">

```text
HTTP request -> Api (Controller) -> Services (logic, interfaces only) -> Infrastructure (Postgres, Cohere, ai-service)
```

</div>

בתרשים, החץ המקווקו עם המשולש (`..|>`) פירושו "מממש את". החץ הרגיל (`-->`) פירושו "משתמש ב". הישויות של Domain (‏`Product`, ‏`Category` וכו') מופיעות במודל הנתונים, בסעיף 10.

<div dir="ltr">

```mermaid
classDiagram
    direction LR
    class AppDbContext {
        +Categories, Audiences, Colors, Sizes
        +Products, ProductVariants, ProductImages
        +StoreSettings, ChatMessages
    }
    class CatalogRepository
    class ChatHistoryRepository
    class SettingsRepository
    class CohereEmbeddingService
    class AiServiceClient
    class SeedDataLoader {
        +RunAsync()
    }
    class DependencyInjection {
        +AddInfrastructure(configuration)$
    }
    class ApiServiceExtensions {
        +AddApi(configuration)$
    }
    class ChatController {
        +PostAsync(ChatRequestDto)
    }
    class ProductsController {
        +GetAsync()
    }
    class ToolsController {
        +GetSchema()
        +GetFacetsAsync()
        +ExecuteAsync(name, JsonElement)
    }
    class RequestIdMiddleware
    class InternalKeyMiddleware
    class GlobalExceptionHandler

    CatalogRepository ..|> ICatalogRepository
    ChatHistoryRepository ..|> IChatHistoryRepository
    SettingsRepository ..|> ISettingsRepository
    CohereEmbeddingService ..|> IEmbeddingService
    AiServiceClient ..|> IAiServiceClient
    CatalogRepository --> AppDbContext
    ChatHistoryRepository --> AppDbContext
    SettingsRepository --> AppDbContext
    SeedDataLoader --> AppDbContext
    SeedDataLoader --> IEmbeddingService
    ChatController --> ChatService
    ProductsController --> ProductCardBuilder
    ToolsController --> ToolRegistry
    ToolsController --> FacetsService
```

</div>

- **Controllers דקים:** מקבלים, קוראים לשירות אחד, מחזירים. ה-Tools יושבים ב-Services ולא ב-Api, כי הם לוגיקה, וצריך לבדוק אותם בלי HTTP.
- **`RequestIdMiddleware`** קורא את `X-Request-Id` (או יוצר) ופותח scope של לוג, כך שהמזהה מופיע בכל שורה.
- **`InternalKeyMiddleware`** חל רק על `/tools/*`. המפתח נקרא בבנאי, ואם הוא חסר **השרת לא עולה**, כי שרת שדוחה כל בקשה בשקט קשה יותר לאבחן (D-95).
- **`GlobalExceptionHandler`** ממפה: `ToolValidationException` ו-`ChatValidationException` ל-400, ‏`AiServiceUnavailableException` ל-503, וכל השאר ל-500 בלי פרטים פנימיים.
- **`Program.cs` קצר:** קורא ל-`AddInfrastructure()` ול-`AddApi()`, טוען נתוני דמו, ובונה את ה-pipeline. ‏`UseForwardedHeaders` ראשון, ו-`UseRateLimiter` אחרי `UseCors`, כדי שגם ל-429 יהיו כותרות CORS (D-139, ‏D-140, ‏D-147).

**משך החיים ב-DI (D-77)** — כלל אצבע אחד:

| משך חיים | מה | למה |
|---|---|---|
| Scoped | `AppDbContext`, ה-Repositories, שירותי הלוגיקה, ה-Tools, ‏`ToolRegistry` | תלויים במסד: אחד לכל בקשה |
| Singleton | `PriceCalculator`, ‏`ImageSelector`, ה-Options, ה-middleware | בלי מצב |
| Transient דרך `AddHttpClient` | `CohereEmbeddingService`, ‏`AiServiceClient` | המחלקה עצמה נוצרת מחדש בכל פעם, אבל החיבור לרשת שמתחתיה ממוחזר. ראו ההסבר מתחת לטבלה |

**למה לקוחות HTTP נרשמים דרך `AddHttpClient`:**
- הדרך הנאיבית היא `new HttpClient()` בכל קריאה ל-Cohere או ל-ai-service. כל אובייקט כזה פותח חיבור רשת משלו. כשהאובייקט נזרק, מערכת ההפעלה משאירה את החיבור תפוס עוד כמה דקות, ליתר ביטחון. תחת עומס החיבורים הפנויים נגמרים (socket exhaustion), וקריאות חדשות נכשלות.
- הפתרון ההפוך, `HttpClient` אחד לכל חיי השרת, מחזיק חיבור פתוח לנצח. אם כתובת ה-IP של השירות השני משתנה (בענן זה יכול לקרות), השרת ממשיך לפנות לכתובת הישנה.
- `AddHttpClient` פותר את שתי הבעיות. ה-`IHttpClientFactory` של .NET מחזיק מאגר של חיבורים, נותן אותם שוב ושוב, ומחליף אותם מדי כמה דקות.
- `CohereEmbeddingService` ו-`AiServiceClient` הם אובייקטים קלים. נוצר אחד חדש בכל פעם שמבקשים אותו (Transient), והוא מקבל `HttpClient` מה-factory, כבר עם הכתובת וה-timeout מההגדרות. רק העטיפה חדשה, והחיבור שמתחת ממוחזר.
- לכן אסור ש-Singleton יקבל לקוח HTTP (D-77). ה-Singleton היה מחזיק את ה-`HttpClient` הראשון לכל חיי השרת, ומחזיר אותנו לבעיה השנייה.

**ההגדרות** נקראות עם `IOptions<T>` ו-`ValidateOnStart()`: ערך לא תקין עוצר את העלייה, ולא מתגלה באמצע שיחה (D-110, ‏D-128).

---

## 12. ה-ai-service (Python): הלולאה מול Claude

### 12.1 המחלקות
*(D-50 עד D-62. השכבה כולה אסינכרונית, D-51)*

<div dir="ltr">

```mermaid
classDiagram
    direction LR
    class main {
        +POST /chat
        +GET /health
        +log_requests middleware
        +get_chat_loop()
    }
    class security {
        +require_internal_key()
    }
    class log_setup {
        +request_id_var ContextVar
        +RequestIdFilter
        +SecretRedactingFilter
    }
    class Settings {
        +anthropic_api_key SecretStr
        +internal_api_key SecretStr
        +backend_url
        +llm_model, llm_effort, llm_max_tokens
        +llm_timeout_seconds, llm_max_retries
        +max_tool_calls, tool_timeout_seconds
    }
    class ChatLoop {
        +ChatLoop(llm, tools, settings)
        +run(history, message) ChatResponse
    }
    class LlmGateway {
        <<abstract>>
        +complete(system, messages, tools) LlmResponse
    }
    class AnthropicGateway
    class LlmResponse {
        +stop_reason
        +text
        +tool_calls
        +raw_content
        +usage
    }
    class ToolsGateway {
        +get_schemas() list
        +get_facets() dict
        +call(name, input) ToolResult
    }
    class ToolResult {
        +content dict
        +is_error bool
    }
    class ToolSystemError {
        <<exception>>
    }
    class prompt_builder {
        +FIXED_RULES
        +build_system(facets) str
    }
    class markers {
        +extract_products(text, allowed_ids) MarkerResult
    }
    class tls {
        +ssl_context (truststore)
    }

    main --> ChatLoop
    main --> security
    main --> log_setup
    main --> Settings
    ChatLoop --> LlmGateway
    ChatLoop --> ToolsGateway
    ChatLoop --> prompt_builder
    ChatLoop --> markers
    AnthropicGateway --|> LlmGateway
    AnthropicGateway --> tls
    ToolsGateway --> tls
    ToolsGateway ..> ToolSystemError : raises
    LlmGateway ..> LlmResponse
    ToolsGateway ..> ToolResult
```

</div>

| קובץ | התפקיד |
|---|---|
| `main.py` | ‏FastAPI: נתיבים וחיווט בלבד. ‏`get_chat_loop` הוא dependency, כדי שבבדיקות אפשר להחליף אותו |
| `config.py` | ‏`Settings` (pydantic-settings). כל שדה כותב במפורש את שם משתנה הסביבה שלו, בלי "קסם" (D-123). סודות כ-`SecretStr` |
| `chat_loop.py` | הלולאה. מקבלת את התלויות בבנאי, בלי ספריית DI |
| `llm_gateway.py` | **המקום היחיד** שמדבר עם ספק LLM. ‏`LlmGateway` מופשט, ו-`AnthropicGateway` מממש. החלפת ספק = מימוש שני, בלי שינוי בלולאה (D-02) |
| `tools_gateway.py` | ‏`/tools/*` של ה-server. ‏200 ← תוצאה, ‏400 ← `is_error`, כל השאר ← `ToolSystemError` |
| `prompt_builder.py` | הכללים הקבועים, ובסוף הערכים החוקיים |
| `markers.py` | אימות ומחיקה של `[P<id>]` |
| `messages.py` | ההודעות הקבועות בעברית |
| `security.py` | בדיקת `X-Internal-Key` עם `hmac.compare_digest` (השוואה בזמן קבוע) |
| `log_setup.py` | ‏JSON ל-stdout, מזהה בקשה ב-`ContextVar`, והסתרת סודות |
| `tls.py` | הקשר SSL אחד עם truststore (ראו §14) |

**ai-service לא שומר שום מצב בין בקשות**, חוץ ממטמון הסכמות. הסכמות משתנות רק בפריסה, ולכן זה לא נחשב מצב. ה-facets נשלפים בכל בקשה (D-09, ‏D-12).

### 12.2 הלולאה

<div dir="ltr">

```mermaid
flowchart TD
    S["run(history, message)"] --> F["schemas (cached) + facets from server"]
    F -- "ToolSystemError" --> FAIL0["fixed message,<br/>outcome = tool_failure<br/>(model never called)"]
    F --> P["system = fixed rules + facets"]
    P --> L["response = await llm.complete(system, messages, tools)"]
    L --> SR{"stop_reason is<br/>max_tokens or refusal?"}
    SR -- yes --> INC["fixed message,<br/>outcome = llm_incomplete"]
    SR -- no --> Q{"response has tool_use?"}
    Q -- no --> M["extract_products(text, allowed_ids)"]
    M --> OK["reply, reply_with_markers,<br/>product_ids, outcome = ok"]
    Q -- yes --> RAW["append assistant raw_content (unchanged)"]
    RAW --> C{"for each tool_use:<br/>tool_calls + 1 <= MAX_TOOL_CALLS?"}
    C -- no --> LIM["fixed message,<br/>outcome = limit_reached"]
    C -- yes --> X["result = await tools.call(name, input)"]
    X -- "ToolSystemError" --> FAIL["fixed message,<br/>outcome = tool_failure"]
    X -- "ok or is_error" --> AID["allowed_ids += product ids<br/>(not from is_error results)"]
    AID --> APP["all tool_results of the round<br/>in ONE user message"]
    APP --> L
```

</div>

- כל `tool_use` נספר. כמה Tools באותו סבב רצים לפי הסדר, וכל התוצאות חוזרות בהודעה אחת (D-57).
- `raw_content` של תשובת המודל, כולל בלוקי החשיבה, חוזר ללולאה בלי שינוי, כפי ש-API של Anthropic דורש.
- **הוספת Tool חדש לא משנה את Python.** הסכמה מגיעה מה-server, וה-Tool רץ דרך `POST /tools/{name}`.

### 12.3 הפרומפט
הכללים המלאים ב-[`ai-service/app/prompt_builder.py`](ai-service/app/prompt_builder.py). בקצרה:
- **עובדות:** מחיר, מלאי, מידות וצבעים **רק** מתוצאות Tools בשאלה הזו. כשאין התאמה, המשפט **הראשון** אומר את זה. לא ממציאים מוצרים. לא אומרים כמה יחידות נשארו, רק אם זמין.
- **Tools:** ערכים מדויקים מהרשימה. מעבירים כל אילוץ. הקהל לפי המין הדקדוקי ("אני מחפשת" ← נשים). גיל של ילד = מידה. ‏`strict` ריק כברירת מחדל. חיפוש אחד, בלי חיפוש חוזר עם פחות אילוצים. מילת צבע אחרי שם מוצר היא צבע.
- **סימונים:** ‏`[P<id>]` אחרי כל מוצר.
- **תחום:** רק קניות בחנות.

כל כלל מהרשימה הזו נוסף כי סט ההערכה תפס כישלון אמיתי (§16.2).

---

## 13. ה-client (Angular)

*(D-63, ‏D-64, ‏D-141 עד D-146)*

<div dir="ltr">

```
+--------------------------------------------------------------+
| header: store name (gradient bar in Elad Systems colors)     |
+--------------------------------------------------------------+
| +-------------+                                              |
| | ChatPanel   |   CatalogPage                                |
| |             |   +------+ +------+ +------+ +------+        |
| | messages    |   | card | | card | | card | | card |        |
| | + cards     |   +------+ +------+ +------+ +------+        |
| |             |   +------+ +------+ +------+ +------+        |
| | [input][>]  |   | card | | card | | card | | card |        |
| +-------------+   +------+ +------+ +------+ +------+        |
+--------------------------------------------------------------+
```

</div>

<div dir="ltr">

```mermaid
classDiagram
    direction LR
    class App {
        shell: header + catalog + chat
    }
    class CatalogPage {
        +products signal~Product[]~
        +status signal~loading|ready|error~
        +ngOnInit() load products
    }
    class ChatPanel {
        +isOpen signal~boolean~
        +messages signal~ChatMessage[]~
        +isWaiting signal~boolean~
        +draft signal~string~
        -sessionId string
        +toggle()
        +send(text)
        +sendExample(question)
    }
    class MessageBubble {
        +message input~ChatMessage~
        +blocks computed~TextBlock[]~
    }
    class ProductCard {
        +product input~Product~
    }
    class WaitingIndicator {
        +text signal~string~
        +ngOnDestroy() clear timers
    }
    class CatalogApi {
        +getProducts() Promise~Product[]~
    }
    class ChatApi {
        +send(sessionId, message) Promise~ChatResponse~
    }
    class formatText {
        <<function>>
        text to blocks, lines, bold segments
    }
    class errorMessageFor {
        <<function>>
        error to Hebrew text
    }

    App *-- CatalogPage
    App *-- ChatPanel
    CatalogPage *-- ProductCard
    ChatPanel *-- MessageBubble
    ChatPanel *-- WaitingIndicator
    MessageBubble *-- ProductCard
    MessageBubble --> formatText
    CatalogPage --> CatalogApi
    ChatPanel --> ChatApi
    ChatPanel --> errorMessageFor
    CatalogPage --> errorMessageFor
```

</div>

- **standalone components ו-signals**, בשמות בסגנון החדש של Angular CLI (`ChatPanel` בקובץ `chat-panel.ts`). בלי Router, כי יש מסך אחד, ובלי ספריית רכיבים.
- **`ProductCard` אחד** בקטלוג ובצ'אט, כי ה-server מחזיר את אותו מבנה בשני המקומות.
- **רק `CatalogApi` ו-`ChatApi` מדברים עם ה-server.** ‏`ChatApi` יוצר `X-Request-Id` לכל שליחה.
- **אבטחת תצוגה:** כל תוכן מהשרת מוצג כטקסט (`{{ }}`), **בלי `innerHTML`**. המודל כותב `**מודגש**` ורשימות, ו-`formatText` (פונקציה רגילה, בלי Angular) מפרקת אותם לבלוקים. התבנית בונה `<strong>` ו-`<ul>` בעצמה. כך גם HTML שהמודל "יכתוב" יוצג כטקסט (D-144).
- **אינדיקציית המתנה** בניסוח שתמיד נכון: "רגע, בודק..." מההתחלה, "עוד רגע..." אחרי 3 שניות, "לוקח קצת יותר זמן מהרגיל..." אחרי 8. לא "בודק מלאי...", כי לפעמים לא מתבצע חיפוש (D-16).
- **בלי הזרמה (streaming):** בשלוש שכבות, כשרק הסבב האחרון ניתן להזרמה, וסימונים שנחתכים בין חלקים, זה היה חצי יום עד יום עבודה. נרשם כשיפור (D-16).
- **עיצוב (D-145, ‏D-146):** צבעים מהלוגו של אלעד מערכות (טורקיז ראשי, מג'נטה ל"אזל מהמלאי"), גופני מערכת (בלי Google Fonts, שנטפרי עלול לחסום), תמונות 3:4, מונה תווים `n/500`, גלילה אוטומטית לתחילת ההודעה האחרונה, ושאלות לדוגמה כשהשיחה ריקה. בטלפון הצ'אט מתחיל סגור, ונפתח כחלון עם רקע מטושטש שסוגר בלחיצה.

---

## 14. אבטחה והגנות עלות

### 14.1 אבטחה

| נושא | הפתרון |
|---|---|
| **המודל אינו גבול אבטחה** | ולידציה, מלאי, מחיר ומזהי מוצרים נאכפים בקוד. ה-Tools לקריאה בלבד |
| **בין השירותים** | מפתח משותף ב-Secret Manager, בכותרת `X-Internal-Key`, נבדק ב-.NET על `/tools/*` וב-Python על `/chat`. בלי מפתח: 401. עובד אותו דבר מקומית ובענן (D-19) |
| **סודות** | אף סוד לא בקוד, ב-`appsettings.json` או במאגר. בענן: Secret Manager. מקומית: ‏`.env` (לא במאגר) ו-`dotnet user-secrets` (D-90) |
| **CORS** | ה-server מתיר רק את המקור של ה-client (D-106) |
| **XSS** | בלי `innerHTML` ב-client (D-144) |
| **Prompt injection דרך ההיסטוריה** | ההיסטוריה נשמרת בשרת. הדפדפן שולח רק `sessionId` והודעה אחת |
| **TLS מאחורי נטפרי** | נטפרי מחליף תעודות. ‏Python משתמש ב-truststore (מאגר התעודות של מערכת ההפעלה). התעודות הישנות של נטפרי חסרות `keyUsage`, ו-Python 3.13+ דוחה אותן בבדיקה הקפדנית. הוסר **רק** הדגל `VERIFY_X509_STRICT`, ונשארו `CERT_REQUIRED` ו-`check_hostname`. נבדק שתעודה לא קשורה עדיין נדחית, ויש לזה בדיקה (D-124). **אין `verify=False` בשום מקום** |

### 14.2 הגנות עלות
*(D-20, ‏D-139, ‏D-140)*

- **הגבלת קצב:** 20 הודעות בדקה לכל IP על `/api/chat` בלבד (fixed window, ה-rate limiter המובנה של ASP.NET Core). הקטלוג לא מוגבל, כי אין בו LLM.
- **ה-IP האמיתי מאחורי Cloud Run:** ‏`UseForwardedHeaders` עם `ForwardLimit = 1` לוקח את הערך **האחרון** ב-`X-Forwarded-For`, שה-proxy של Google הוסיף. לקוח שמזייף את הכותרת לא עוקף את המגבלה. בלי זה, כל העולם היה חולק מונה אחד.
- **אורך הודעה:** עד 500 תווים, נבדק ב-.NET **לפני** הקריאה ל-ai-service.
- **בקשה שנדחית לא עולה כסף:** 429 ו-400 נעצרים ב-.NET. ‏Python ו-Claude לא נקראים.
- **גבולות הלולאה:** עד 5 קריאות ל-Tools לשאלה.
- **מופעים:** server עד 2, השאר עד 1, ומינימום 0.
- **תקרות:** 4 דולר ב-Anthropic. תקציב GCP של 10 דולר לחודש עם התראות ב-50% וב-90%.
- **המודל:** ‏Haiku 5.5 עולה כ-0.12 סנט לשאלה, כלומר כ-3,000 שאלות ב-4 דולר. ‏Sonnet היה עולה פי 28 (D-138).
- **פשרה מתועדת:** המונה בזיכרון של כל מופע. עם 2 מופעים המגבלה האפקטיבית מגיעה עד 40 בדקה.

<div dir="ltr">

```mermaid
sequenceDiagram
    autonumber
    participant NG as Angular
    participant API as .NET /api/chat
    participant PY as Python

    NG->>API: POST /api/chat
    alt more than 20 requests this minute from this IP
        API-->>NG: 429 RATE_LIMITED
    else message longer than 500 chars
        API-->>NG: 400 MESSAGE_TOO_LONG
    else ai-service unreachable or 5xx
        API->>PY: POST /chat
        PY--xAPI: failure
        API-->>NG: 503 AI_UNAVAILABLE
    else normal case
        API->>PY: POST /chat
        PY-->>API: {reply, replyWithMarkers, productIds, outcome}
        API-->>NG: 200 {reply, products}
    end
    Note over API,PY: in the first two cases<br/>Python and Claude are never called
```

</div>

---

## 15. לוגים

*(D-43, ‏D-47, ‏D-53)*

- **מזהה בקשה אחד** (`X-Request-Id`) נוצר בדפדפן, ועובר ל-server, ל-ai-service ובחזרה לכל קריאה ל-`/tools/*`. הוא מופיע בכל שורת לוג בכל שכבה. כך עוקבים אחרי שאלה אחת מתחילתה ועד סופה.
- **בכל שכבה:** כל בקשה ותשובה, כולל הגוף, הסטטוס ומשך הזמן.
- **ב-ai-service:** הפרומפט המלא בכל סבב, כל קריאה ל-Tool עם הקלט והפלט, התשובה הגולמית עם הסימונים, ושורת סיכום: טוקנים, עלות משוערת בדולרים, `outcome` ומספר הקריאות.
- **ב-server:** השאילתות של EF Core עם ערכי הפרמטרים, החלופות שחושבו ולמה, והקריאות ל-Cohere.
- **פורמט:** ‏JSON מובנה ל-stdout. מקומית בטרמינל של docker compose, ובענן ב-Cloud Logging.
- **סודות מוסתרים:** `X-Internal-Key` ומפתחות Anthropic ו-Cohere. ב-Python בשתי שכבות: `SecretStr`, ו-filter שמחליף כל מופע של ערך סוד ב-`***`. ב-.NET, ‏`HttpLogging` מסתיר כל כותרת שלא הותרה במפורש.
- **החלטה מודעת:** תוכן השיחות **כן** נרשם, בשביל דיבאג ובשביל ההצגה בראיון. במערכת עם משתמשים אמיתיים זה היה משתנה.

---

## 16. בדיקות וסט ההערכה

### 16.1 שכבות הבדיקה

| שכבה | כלי | מה נבדק | כמות |
|---|---|---|---|
| ‏.NET יחידה | xUnit, ‏fakes כתובים ביד (בלי ספריית mocking), בלי מסד | החיפוש, כל סוג חלופה, כיבוד `strict`, קטגוריה וקהל לא מורפים, ה-resolver, ה-Tools, `ChatService` (היסטוריה, אורך, שמירה), `ProductCardBuilder`, `PriceCalculator`, `ImageSelector`, ובדיקת הסנכרון בין הסכמה הכתובה ביד למחלקת הקלט | 133 |
| ‏.NET לקוח Cohere | xUnit עם `HttpMessageHandler` מדומה | timeout, שגיאות, מפתח חסר | 20 |
| ‏.NET אינטגרציה | xUnit מול Postgres אמיתי (מסד `shop_test`), `Category=Integration` | השאילתה עצמה: כל מסנן, הסתרת וריאנט שאזל, טווחי החלופות, הדירוג הווקטורי, ההיסטוריה, טעינת נתוני הדמו | ‏~30 |
| ‏Python יחידה | pytest עם `FakeLlm`, ‏`FakeToolsGateway` ו-`httpx2.MockTransport`. **אף בדיקה לא קוראת ל-Anthropic** | הלולאה (מסלול תקין, 400 שחוזר למודל, תקלה שעוצרת בלי קריאה נוספת, מגבלת קריאות, `llm_incomplete`), מיפוי התשובות של ה-server, הסימונים, ה-API, הלוגים והסתרת הסודות, TLS | 99 |
| Angular יחידה | vitest דרך `ng test` | תשובה וכרטיסים, שגיאה כהודעת מערכת, שאלות לדוגמה, אינדיקציית המתנה לפי זמן, `formatText` (כולל HTML מהשרת שנשאר טקסט) | 38 |
| מקצה לקצה | Playwright, מול docker compose | 429 מוצג כהודעת מערכת. הודעה של 501 תווים נדחית ב-server | 2 |
| הערכה | pytest מול Claude אמיתי וה-server האמיתי, `eval` | ראו 16.2 | 17 שאלות × 3 |

**למה fakes ולא mocking:** fake כתוב ביד ברור יותר להסבר, ולא דורש עוד חבילה. **למה לא EF InMemory:** הוא לא תומך בדירוג הווקטורי ומתנהג אחרת ממסד אמיתי. השאילתה היא הלב של המערכת, ולכן היא נבדקת מול Postgres (D-78, ‏D-99).

### 16.2 סט ההערכה מול LLM אמיתי
*(D-136 עד D-138, הפירוט ב-[docs/EVAL_RESULTS.md](docs/EVAL_RESULTS.md))*

בדיקות יחידה עם LLM מדומה בודקות את הקוד, אבל לא אם **המודל** מבין עברית ועוקב אחרי הכללים. לכן נבנה סט הערכה:
- **E-1 עד E-10, שאלות כיול:** מולן שונה הפרומפט. כוללות את השאלה מהמטלה, "ולא שקל יותר", שאלת המשך, תיאור חופשי, שאלה מחוץ לתחום, "שמלה לגבר", ומוצר שלא קיים.
- **G-1 עד G-7, שאלות הכללה:** **לא מכיילים מולן.** הן שונות בצבע, בצורה הדקדוקית ובקטגוריה, כדי לתפוס התאמת יתר של הפרומפט לשאלות הכיול.
- **כל שאלה רצה 3 פעמים**, כי המודל לא דטרמיניסטי.
- **בכל שאלה נבדק:** ‏`outcome` הוא `ok`. **כל מחיר בטקסט מופיע בתוצאות ה-Tools** של אותה שאלה. אין חיפוש חוזר עם פחות אילוצים. ובנוסף בדיקה ספציפית לכל שאלה (המוצר הנכון, הקהל הנכון, אין קריאה ל-Tool וכו').
- **קוד הייצור לא שונה בשביל הבדיקות:** השערים האמיתיים עטופים במחלקות שרק רושמות מה עבר דרכן.

| סט | מודל | עברו | עלות |
|---|---|---|---|
| E (כיול) | Haiku 5.5 | **30/30** | ‏$0.039 |
| G (הכללה) | Haiku 5.5 | **19/21** | ‏$0.025 |
| G (הכללה) | Sonnet 5.5 | 21/21 | ‏$0.69 |

**מה הסט מצא, ואיך תוקן:**

| הכישלון | הסיבה | התיקון |
|---|---|---|
| אחרי חיפוש בלי התאמות, לא הוצגו חלופות | המודל שם ב-`strict` את כל האילוצים | `strict` ריק כברירת מחדל, בפרומפט ובתיאור ה-Tool |
| נעל ב-329 הוצעה ל"ולא שקל יותר" | המודל חיפש שוב בעצמו בלי `strict` | "לא מחפשים שוב עם פחות אילוצים", ובדיקה אוטומטית חדשה |
| נעליים לא לבנות הוצגו כ"מצאתי" | "לבנות" נקרא כ"בשביל בנות" | מילת צבע אחרי שם מוצר היא צבע. קהל ילדים רק במפורש |
| "בגיל 8" לא נשלח כמידה | נשלח כטקסט חופשי | מידות ילדים הן גילים. אומת בשאלה חדשה (G-7) |
| שאלות על תיאור חופשי עברו במקרה | ל-server חסר מפתח Cohere | תיקון סביבה, לא קוד |

**ההחלטה (D-138):** נשארים עם Haiku 5.5. ‏Sonnet טוב יותר רק ב-G-6 ("נעליים לבנות לבנות שלי"), משפט שגם אדם היה מתלבט בו, ובמחיר פי 28. לא נוסף כלל ספציפי ל-G-6, כדי לא ליצור התאמת יתר. החלפת מודל היא משתנה סביבה אחד.

---

## 17. פריסה, CI וענן

<div dir="ltr">

```mermaid
flowchart LR
    DEV["feature branch<br/>card-x.y-name"] -- "PR" --> MAIN["main"]
    MAIN -- "PR" --> DEP["deployment"]
    CI["GitHub Actions CI<br/>server / ai-service / client<br/>build + tests"] -. "required to merge" .-> MAIN
    CI -. "required to merge" .-> DEP
    DEP -- "push triggers<br/>(file filter per folder)" --> CB["Cloud Build<br/>cloudbuild.yaml, _SERVICE"]
    CB --> AR["Artifact Registry"]
    CB --> RUN["Cloud Run<br/>new revision, same URL"]
```

</div>

- **ענף לכל כרטיס**, ‏PR ל-`main`, ופריסה = PR מ-`main` ל-`deployment` (D-61, ‏D-133, ‏D-148).
- **CI:** בכל PR רצים במקביל build ובדיקות של שלוש השכבות. ‏Ruleset ב-GitHub חוסם push ישיר ו-merge בלי CI ירוק. ב-CI אין קריאות בתשלום ואין secrets.
- **Cloud Build:** קובץ `cloudbuild.yaml` אחד לשלושת השירותים, עם המשתנה `_SERVICE`. כל טריגר בונה רק כשהתיקייה שלו השתנתה. הבנייה עם BuildKit, כי ה-Dockerfiles משתמשים ב-`RUN --mount=type=secret` לתעודת נטפרי בבנייה המקומית (D-135).
- **כתובות קבועות:** לא מוחקים שירות ולא משנים לו שם. כל פריסה היא revision חדש באותה כתובת. זה תנאי לאישור של נטפרי, שניתן לכתובת.
- **ההקמה בקונסולה, בלי gcloud במחשב המקומי.** ‏gcloud רץ רק בתוך Cloud Build.
- **Cloud SQL:** ‏PostgreSQL 16, ‏`db-f1-micro`, ‏pgvector. החיבור מ-Cloud Run דרך socket מובנה, בלי Authorized networks.
- **מלכודות שנפתרו בדרך** (מתועדות ב-D-133 עד D-135): בנייה בלי BuildKit, משתנה מקונן ב-Cloud Build שלא הוחלף, פורט שגוי, משתמש שגוי במחרוזת החיבור, והרשאות חסרות לחשבון השירות.

---

## 18. ההחלטות המרכזיות, ומה נפסל

כל החלטה בפרויקט (148 בסך הכול) מתועדת ב-[docs/DECISIONS.md](docs/DECISIONS.md) במבנה קבוע: **ההחלטה, למה, מה נפסל ולמה, ושיפור עתידי.** אלה המרכזיות:

| # | ההחלטה | למה | נפסל |
|---|---|---|---|
| D-01 | ‏.NET הוא נקודת הכניסה היחידה ובעל הנתונים. ‏Python ניגש לנתונים רק דרך ה-Tools | דרישת המטלה (Tools ב-.NET), והמודל לא יכול לענות על מחיר בלי לעבור דרך קוד שבודק מול המסד | — |
| D-02, ‏D-138 | ‏Claude Haiku 5.5, מאחורי `LlmGateway` אחד | עובר את סט ההערכה, וזול פי 28 מ-Sonnet | Sonnet 5.5 (יקר, טוב רק במקרה דו-משמעי). Haiku 4.5 (יקר פי 10, דור קודם). ‏Gemini (חסום בנטפרי) |
| D-99 | ‏PostgreSQL + pgvector בכל הסביבות | עובד בנטפרי, וכולל טיפוס וקטורי | SQL Server 2025 (היעד המקורי, האימג' לא אושר בנטפרי בזמן). ההפרדה בין השכבות הפכה את ההחלפה לזולה |
| D-08 | עברית חופשית: המודל ממפה לפרמטרים, SQL מסנן, ו-`text` מדורג לפי embeddings אחרי הסינון | המודל טוב בהבנת עברית, SQL טוב בסינון מדויק | חיפוש מילולי (נכשל בנטיות). חיפוש סמנטי בלבד (לא מבטיח תנאים קשיחים) |
| D-09 | הערכים החוקיים נשלפים בכל בקשה ונכנסים לסוף הפרומפט. **לא Tool** | חוסך סבב שלם מול ה-LLM בכל חיפוש, והמודל לא מנחש | ‏Tool `get_catalog_facets` (מתאים לקטלוג ענק) |
| D-10 | שני Tools בלבד: `search_products` ו-`get_product_details` | כל Tool עושה דבר אחד. מודל קטן טועה יותר בין Tools דומים | ‏`check_availability` נפרד (חופף). ‏Tool כללי אחד (סכמה עמומה) |
| D-11 | חלופות בקוד, אחת מכל סוג, עם `strict`. ההגדרות ב-`StoreSettings` | הדרישה המפורשת מובטחת בקוד ונבדקת | ‏Tool `suggest_alternatives`. המודל מרפה בעצמו. חלופה אחת "הכי טובה". ספים בקובץ הגדרות |
| D-12 | ‏Tool = מחלקה אחת עם סכמה כתובה ביד, ובדיקת סנכרון | מקור אמת אחד. ‏Tool חדש לא משנה את Python | סכמות משוכפלות ב-Python (חוסר סנכרון שקט) |
| D-13 | 400 חוזר למודל. תקלת מערכת עוצרת עם הודעה קבועה | כשאין נתון, המודל לא מנחש | — |
| D-15 | הכרטיסים נבנים ב-.NET מהמסד. מהמודל רק מזהים, דרך סימונים מאומתים | המחיר בכרטיס תמיד אמיתי | טקסט בלבד. ‏JSON מהמודל. כרטיס לכל תוצאה. Tool מאולץ `respond` |
| D-16 | בלי הזרמה. אינדיקציית המתנה מבוססת זמן | הזרמה בשלוש שכבות עם סימונים שנחתכים: חצי יום עד יום | ‏SSE. הודעות "בודק מלאי..." שלא תמיד נכונות |
| D-17 | היסטוריה ב-SQL דרך .NET, עם הסימונים | פותר "את זה", ו-ai-service נשאר בלי מצב | היסטוריה בזיכרון של Python. הדפדפן שולח היסטוריה (זיוף) |
| D-19 | מפתח פנימי משותף בין השירותים | ה-server חייב להיות ציבורי, ומקומית אין IAM | ‏Cloud Run IAM לבד (נשאר השיפור הראשון) |
| D-41, ‏D-67, ‏D-74 | ארבעה פרויקטים, ‏Repository לכל תחום, ושכבת הלוגיקה לא מכירה את המסד | הפרדה שהקומפיילר אוכף, ולוגיקה שנבדקת בלי מסד | ‏N-tier שבו Services תלוי ב-DAL. ‏`IAppDbContext`. ‏Repository לכל טבלה. ‏CQRS |
| D-72 | ממשקים רק בגבולות | לכל ממשק יש סיבה | ממשק לכל שירות |
| D-73 | שגיאות כ-`ProblemDetails` עם שדות החוזה | התקן של ASP.NET Core, בלי לשבור את החוזה | ‏JSON חופשי |
| D-114 | הדירוג לפי דמיון נכתב ב-LINQ: ה-Repository קורא את עמודת הווקטור עם `EF.Property<Vector>`, ו-EF מתרגם ל-`<=>` של pgvector | הסינון רץ לפני הדירוג, בלי SQL שנכתב ביד, ו-Domain נשאר עם `float[]` בלי תלות במסד (פירוט בסעיף 9) | ‏`FromSql`: הסינון רץ אחרי ה-`LIMIT`, וחוזרות פחות תוצאות או אף אחת. ‏`Vector` ב-Domain: מכניס ל-Domain תלות ב-Postgres |
| D-115 | כש-Cohere נופל, החיפוש עובד בלי דירוג | שירות משני לא חוסם את העיקר | 500 על כל כשל. התעלמות שקטה מ-`text` |
| D-122 | ai-service תלוי ב-server, לא להפך | אפשר לקנות בלי עוזר | — |
| D-137 | כללי הפרומפט כוילו מול סט הערכה עם שאלות הכללה | כל כלל תיקן כישלון שנמדד | אכיפה בקוד של "לא מורידים אילוצים" (רק המודל יודע מה הלקוח ביקש) |
| D-139, ‏D-140 | הגבלת קצב לפי ה-IP האמיתי, ואורך הודעה, לפני ה-LLM | בקשה שנדחית לא עולה כסף | לקחת את הערך הראשון ב-`X-Forwarded-For` (ניתן לזיוף) |
| D-144 | ‏Markdown מוגבל בלי `innerHTML` | תשובה קריאה, ובטוחה | ספריית Markdown עם sanitize. איסור Markdown בפרומפט |
| D-148 | ‏CI חובה לפני merge ל-`main` ול-`deployment` | ‏Cloud Build פורס כל מה שמגיע ל-`deployment` | בדיקות בתוך Cloud Build (עוצר רק את הפריסה). ‏pre-push hook (עוקפים אותו) |

---

## 19. שיטת העבודה

### 19.1 תיעוד לפני קוד
לפני שורת הקוד הראשונה נכתבו [SPEC](docs/SPEC.md) (מה בונים, כולל קריטריוני קבלה), [API](docs/API.md) (החוזים בין השכבות), [ARCHITECTURE](docs/ARCHITECTURE.md) (כל התרשימים שב-README הזה ועוד), [TEST_PLAN](docs/TEST_PLAN.md) ו-[WORK_PLAN](docs/WORK_PLAN.md). הארכיטקטורה אושרה בשני שלבים: קודם כל שכבה כקופסה שחורה עם החוזים שלה, ורק אחר כך הפירוק למחלקות ולקבצים בתוך כל שכבה (D-22, ‏D-30).

### 19.2 החלטה, הצעה, שאלה
כל פרט במסמכים מסומן:

| סימון | משמעות | מותר לממש? |
|---|---|---|
| **D-xx** | החלטה שאושרה במפורש, עם נימוק ועם מה שנפסל | כן |
| **P-xx** | הצעה שממתינה לאישור ([OPEN_ITEMS](docs/OPEN_ITEMS.md)) | רק אחרי אישור |
| **O-xx** | שאלה פתוחה או בדיקה טכנית | לא. קודם עונים |

ההחלטות נבחנו **אחת אחת**, עם השיקולים של כל אפשרות. כשמשהו לא היה ברור, הוא הוסבר עם דוגמה קונקרטית של מה נשלח ומה חוזר. כך נוצרו 148 החלטות מתועדות, וכל אחת מהן היא תשובה מוכנה ל"למה עשית את זה ככה?".

**בדיקות טכניות לפני החלטה:** כשההחלטה תלויה בעובדה, היא נבדקה קודם. דוגמאות: השוואת שני מודלי embeddings על הקטלוג האמיתי ([EMBEDDINGS_EVAL](docs/EMBEDDINGS_EVAL.md)). שש דרכים לכתוב את הדירוג הווקטורי ב-EF, כל אחת עם `ToQueryString()` והרצה על Postgres אמיתי (D-114). ניסוי שיטתי של שרשראות התעודות של נטפרי, כולל ביקורת שהאימות עדיין דוחה תעודה זרה (D-124). חוות דעת של מומחים על הגישה לנתונים ב-.NET ([REVIEW_DATA_ACCESS](docs/REVIEW_DATA_ACCESS.md)).

### 19.3 משימות ב-Trello
לוח Trello הוא מקור האמת למשימות. לכל כרטיס יש מטרה, הקשר (מזהי D, ‏P ו-O), תוצר, תלויות, וצ'קליסט "מתי זה גמור" בניסוח של "שולחים X ומקבלים Y" (D-40, ‏D-42). הרשימות: ToDo, ‏Doing, ‏Ready To Check, ‏Blocked, ‏Done. רק המפתחת מעבירה כרטיס ל-Done. העבודה חולקה לארבעה ימים: שלד, נתונים ו-Tools; שירות ה-AI; ממשק וענן; ליטוש והגשה. כרטיסי הענן הוקדמו, כדי שאישור נטפרי לכתובות לא יעכב את הבדיקות.

### 19.4 עבודה עם Claude Code
הפרויקט נכתב עם Claude Code ב-VS Code וב-Visual Studio במקביל, לפי כללים כתובים ב-[CLAUDE.md](CLAUDE.md).

**כללים שעזרו:**
- כרטיס אחד בכל פעם, ותוכנית לפני קוד.
- לא ממציאים דרישות, נתונים או מספרים. מה שלא מוגדר נשאל.
- קוד מפורש ולא "חכם": בלי reflection, בלי ספריות שאין להן צורך עכשיו, הערה בעברית בראש כל קובץ, והערות שמסבירות "למה".
- חבילה חדשה ופעולה הרסנית רק באישור, עם הסבר למה.
- ‏Claude Code לא עושה commit ולא push. הוא מציע הודעת commit, והמפתחת מבצעת (D-44).
- בסוף כל כרטיס, [HANDOFF.md](docs/HANDOFF.md) מתעדכן, כך שכל שיחה חדשה ממשיכה בדיוק מאותה נקודה.

### 19.5 Git
- ענף לכל כרטיס, בפורמט `card-<מספר>-<תיאור>`, למשל `card-2.2-claude-loop`. כל הודעת commit מתחילה בשם הענף (D-61).
- ‏PR ל-`main` עם CI חובה, ופריסה דרך PR ל-`deployment` (D-148).

### 19.6 עומק לפני רוחב
הכלל שהנחה אותי לאורך כל העבודה: מעט פיצ'רים שעובדים מצוין עדיפים על הרבה פיצ'רים שעובדים בערך.

**מה ויתרתי עליו בכוונה:** כל החלק של החנות ככזו: עגלת קניות, קופה ותשלום, הזמנות, הרשמה וממשק ניהול. גם הזרמת התשובה (streaming) לא נכנסה.

**על מה השקעתי במקום זה:**
- התנהגות מדויקת כשאין התאמה: חלופות שמחושבות בקוד, עם `strict`.
- אימות של כל מחיר ומוצר שמוצג ללקוח.
- טיפול בכל סוג כשל, עם הודעה ברורה ללקוח.
- סט הערכה שמודד את המודל מול ה-server האמיתי.
- הגנות עלות, ופריסה מלאה לענן עם CI.

**למה:** מה שהמטלה בודקת הוא עוזר AI שעונה לפי נתונים אמיתיים. עגלה וקופה הן עבודה מוכרת שלא מוסיפה לשאלה הזו. לעומת זאת, ההבדל בין דמו של צ'אטבוט למערכת שאפשר לסמוך עליה נמצא בדיוק במקרי הקצה, ושם השקעתי.

---

## 20. מה לא הספקתי

| נושא | מה חסר | איך הייתי עושה |
|---|---|---|
| **Cloud Run IAM בין השירותים** | ai-service ציבורי טכנית, ומוגן רק במפתח | ‏`--no-allow-unauthenticated`, ו-.NET קורא לו עם אסימון זהות של חשבון שירות עם `run.invoker`. **העדיפות הראשונה** (D-19, ‏D-24) |
| **החנות עצמה: עגלה, קופה, תשלום והזמנות** | ויתרתי בכוונה, כדי להתמקד בעוזר ה-AI (סעיף 19.6) | טבלאות `Carts` ו-`Orders`, ושירות שמשתמש ב-`IPriceCalculator` הקיים ובודק מלאי בקוד ברגע ההזמנה. בהמשך: כפתור "הוספה לעגלה" בכרטיס המוצר שבצ'אט |
| **הרשמה וניהול משתמשים** | האתר פתוח, `UserId` תמיד NULL | העמודה כבר קיימת (D-18) |
| **`tool_failure` בסט ההערכה** | פעמיים מתוך כ-110 הרצות, בלי שגיאה בלוג של ה-server. כנראה ה-timeout של 5 שניות | למדוד זמני Tool בלוגים, ולכייל את `TOOL_TIMEOUT_SECONDS` |
| **בדיקות אינטגרציה ו-e2e ב-CI** | רצות רק מקומית | קונטיינר `pgvector/pgvector:pg16` ב-`services:` של GitHub Actions |
| **בדיקות אוטומטיות לאילוצי הסכמה** | וריאנט כפול, מלאי שלילי ותמונה כללית כפולה נבדקו ידנית ב-psql (D-91) | בדיקות אינטגרציה שבודקות את `ConstraintName` |
| **e2e לשאלה עם כרטיסים ול-503** | שתי בדיקות ה-e2e בודקות רק דחיות בחינם | בדיקה בתשלום, מסומנת בנפרד |
| **תמונה לכל צבע** | היום יש תמונה אחת לכל מוצר | כמה תמונות לכל מוצר, אחת לכל צבע, ב-Cloud Storage. הסכמה כבר תומכת בזה (`ProductImages.ColorId`), ו-`ImageSelector` כבר בוחר את התמונה בצבע המבוקש |
| **נוסח `LIMIT_REACHED`** | עדיין טיוטה (P-16) | — |
| **השוואה ל-GPT-6 Luna** | באותו מחיר כמו Haiku | מימוש שני של `LlmGateway`, בלי לגעת בלולאה (D-02) |

---

## 21. מה הייתי משפרת

**ביצועים וסקייל**
- **מונה הגבלת קצב משותף** בין המופעים (Redis או המסד), כותרת `Retry-After`, ומחיצה לפי רשת ‎/64 ב-IPv6 (D-140).
- **אינדקס HNSW** על העמודה הווקטורית: מיותר ב-30 מוצרים, נחוץ באלפים.
- **Embeddings בקבוצות של 96** (המגבלה של Cohere), וחישוב מחדש אוטומטי כשתיאור מוצר משתנה.
- **Prompt caching** לחלק הקבוע של הפרומפט (O-07).
- **עימוד וסינון בקטלוג** כשהוא יגדל (D-76).
- **ערכים חוקיים לפי קטגוריה** כשהקטלוג יגדל, כדי שהפרומפט לא יתנפח (D-09).

**חוויית משתמש**
- **הזרמה** של התשובה, וסטטוס אמיתי לפי השלב בלולאה (D-16).
- **שם לחנות**, ורשימה ממוספרת ב-`formatText`.

**אמינות ותצפיתיות**
- **`/health` של ai-service** שבודק גם את ה-server ואת Anthropic, ומצב Cohere ב-`/health` של ה-server.
- **מגבלת זמן כוללת לבקשה ב-ai-service**, קצרה מזו של ה-server, כדי שהלקוח יקבל הודעה קבועה ולא 503 (D-127).

**קוד**
- לאחד את חישוב המידות והצבעים שבמלאי, שכתוב היום פעמיים (D-130).
- `CHECK (Role IN ('user', 'assistant'))` במסד (D-82).
- `AddServices()` נפרד לשכבת Services, אם היא תגדל (D-147).
- הסרת הבדיקה הקפדנית של TLS רק בסביבה המקומית, עם משתנה סביבה (D-124).
- ‏MCP במקום REST בין Python ל-.NET (D-01).

**מוצר**
- **ממשק ניהול** ל-`StoreSettings` (D-11).
- **RAG על מידע החנות:** משלוחים, החזרות ומדריך מידות, כ-Tool בשם `search_store_info` (D-08).

---

## 22. מפת המסמכים

| מסמך | מה יש בו |
|---|---|
| [docs/HANDOFF.md](docs/HANDOFF.md) | נקודת כניסה: מצב נוכחי, מה הושלם בכל כרטיס, ומלכודות שנפתרו |
| [docs/DECISIONS.md](docs/DECISIONS.md) | כל 148 ההחלטות, כולל מה נפסל ולמה |
| [docs/SPEC.md](docs/SPEC.md) | מה בונים: רכיבים, מחלקות, התנהגות וקריטריוני קבלה |
| [docs/API.md](docs/API.md) | החוזים בין השכבות: בקשות, תשובות ושגיאות |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | כל התרשימים: רכיבים, פריסה, ER, מחלקות ותרשימי רצף |
| [docs/CATALOG.md](docs/CATALOG.md) | תוכן הקטלוג ומקרי הקצה |
| [docs/TEST_PLAN.md](docs/TEST_PLAN.md) | שכבות הבדיקה |
| [docs/EVAL_RESULTS.md](docs/EVAL_RESULTS.md) | תוצאות סט ההערכה וההשוואה בין המודלים |
| [docs/EMBEDDINGS_EVAL.md](docs/EMBEDDINGS_EVAL.md) | ההשוואה בין מודלי ה-embeddings |
| [docs/REVIEW_DATA_ACCESS.md](docs/REVIEW_DATA_ACCESS.md) | סקירת אפשרויות הגישה לנתונים, לחוות דעת מומחים |
| [docs/WORK_PLAN.md](docs/WORK_PLAN.md) | תוכנית העבודה לפי ימים |
| [docs/OPEN_ITEMS.md](docs/OPEN_ITEMS.md) | הצעות ושאלות שעדיין פתוחות |
| [docs/VIDEO.webm](docs/VIDEO.webm) | סרטון מצגת על הפרויקט |
| [docs/VIDEO.html](docs/VIDEO.html) | המצגת כקובץ HTML שמתקדם לבד |
| [docs/VIDEO_PROMPT.md](docs/VIDEO_PROMPT.md) | הפרומפט שממנו נוצרה המצגת |
| [CLAUDE.md](CLAUDE.md) | כללי העבודה עם Claude Code (ועוד אחד בכל שכבה) |

</div>
