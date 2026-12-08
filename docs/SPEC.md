# SPEC: עוזר קניות חכם לחנות אופנה

> **למי המסמך מיועד:** ל-Claude Code ב-VS Code, ולמפתח שמסביר את הקוד בראיון.
> **איך לקרוא:** כל פרט מסומן במקור שלו. **D-xx** היא החלטה שאושרה ([DECISIONS.md](DECISIONS.md)). **P-xx** היא הצעה שממתינה לאישור ([OPEN_ITEMS.md](OPEN_ITEMS.md)). **O-xx** היא שאלה פתוחה.
> **חוזים מלאים:** [API.md](API.md). **שרטוטים:** [ARCHITECTURE.md](ARCHITECTURE.md).

---

## 1. המטרה וההיקף

**הבעיה, מתוך המטלה:** לקוחות של חנות אופנה בסגנון Next שואלים בעברית חופשית, למשל "אני מחפשת נעלי ספורט לבנות במידה 38 עד 300 ש"ח". העוזר עונה **על סמך מלאי ומחירים אמיתיים בלבד**, ממליץ על פריטים מתאימים, ו**מתנהג בצורה הגיונית גם כשאין מה להציע**.

**בפנים (D-24):**
- צ'אט בעברית.
- שני Tools ב-.NET.
- חלופות כשאין התאמה.
- היסטוריה לפי שיחה.
- כרטיסי מוצר מהמסד.
- דירוג סמנטי לתיאור חופשי.
- הגנות עלות.
- פריסה ל-GCP.

**אם יישאר זמן, לפי הסדר (D-24):**
1. ‏Cloud Run IAM
2. הרשמה וניהול משתמשים

**מחוץ להיקף:** עגלה ותשלום.

**האתר (D-63):** דף קטלוג עם תמונות, וחלון צ'אט בצד שמאל.

**עקרונות על (D-01, ‏D-13, ‏D-21):**
1. **המודל אינו גבול אבטחה.** כל מה שאסור צריך להיות בלתי אפשרי בקוד.
2. **מחיר ומלאי מגיעים רק מתוצאת Tool מאותה בקשה.** כשאין נתון, לא מנחשים.
3. **קוד פשוט שאפשר להסביר שורה אחר שורה.** עומק עדיף על רוחב.

---

## 2. קריטריוני קבלה *(P-26)*

| # | קריטריון | איך בודקים |
|---|----------|-------------|
| AC-1 | השאלה מהמטלה ("נעלי ספורט לבנות במידה 38 עד 300") מחזירה רק מוצרים שיש מהם מלאי בלבן במידה 38, ושמחירם עד 300 | xUnit על `ProductSearchService`, ובדיקה ידנית מקצה לקצה בענן |
| AC-2 | כל מחיר שמופיע בכרטיס מגיע מהמסד | הקוד: הכרטיסים נבנים ב-`ProductCardBuilder` בלבד |
| AC-3 | כל מחיר שמופיע בטקסט קיים בתוצאות ה-Tools של אותה שאלה | סט ההערכה |
| AC-4 | פריט שאזל במידה המבוקשת לא מוצג כזמין | xUnit |
| AC-5 | כשאין התאמה, המשפט הראשון אומר את זה, ומוצעות חלופות אמיתיות שמסומנות כחלופות | xUnit על `AlternativesFinder`, וסט ההערכה |
| AC-6 | תנאי שמופיע ב-`strict` לא מורפה | xUnit |
| AC-7 | שאלה מחוץ לתחום מוחזרת בנימוס לנושא הקניות, בלי קריאה ל-Tool | סט ההערכה |
| AC-8 | תקלת מערכת ב-Tool מחזירה הודעה קבועה, והמודל לא נקרא שוב | pytest עם LLM מדומה |
| AC-9 | המודל לא יכול לגרום להצגת כרטיס של מוצר שלא הופיע בתוצאת Tool | pytest על `extract_products` |
| AC-14 | תשובה שנקטעה (`max_tokens` או `refusal`) מחזירה הודעה קבועה עם `outcome=llm_incomplete` (D-55) | pytest עם LLM מדומה |
| AC-10 | "יש את זה בכחול?" אחרי חיפוש מתייחס למוצר הנכון, ובודק מלאי מחדש | סט ההערכה |
| AC-11 | יותר מ-20 הודעות בדקה מאותה כתובת IP מחזירות 429. הודעה מעל 500 תווים מחזירה 400 | בדיקת אינטגרציה |
| AC-12 | נתיבי `/tools/*` ו-`/chat` מחזירים 401 בלי `X-Internal-Key` | בדיקת אינטגרציה ו-pytest |
| AC-13 | בדיקת הסנכרון בין הסכמה למחלקת הקלט עוברת לכל Tool | xUnit |

---

## 3. מבנה המאגר *(P-01)*

```
/
├── CLAUDE.md
├── README.md                      # בעברית (D-25). נכתב ביום 4
├── docker-compose.yml             # sqlserver, backend, ai-service, client
├── .env.example                   # כל משתני הסביבה, בלי ערכים אמיתיים
├── docs/                          # התיקייה הזו
├── server/                        # .NET (D-27). four projects (D-67); breakdown in card 0.4
│   ├── Shop.Api/
│   │   ├── Controllers/           # ChatController, ToolsController, HealthController
│   │   ├── Chat/                  # ChatService, ChatHistoryStore, ProductCardBuilder, AiServiceClient
│   │   ├── Tools/                 # ITool, ToolRegistry, SearchProductsTool, GetProductDetailsTool, Inputs
│   │   ├── Catalog/               # ProductSearchService, AlternativesFinder, CatalogValueResolver,
│   │   │                          # FacetsService, PriceCalculator, ImageSelector
│   │   ├── Settings/              # ISettingsService, SettingsService
│   │   ├── Embeddings/            # IEmbeddingService, CohereEmbeddingService
│   │   ├── Data/                  # AppDbContext, Entities/, Migrations/, SeedDataLoader, SeedData.json
│   │   ├── Infrastructure/        # InternalKeyMiddleware, error mapping
│   │   └── Program.cs
│   └── Shop.Api.Tests/            # xUnit
├── ai-service/                    # D-50 (approved)
│   ├── CLAUDE.md                  # layer rules (D-60)
│   ├── app/
│   │   ├── main.py                # FastAPI wiring: /chat, /health
│   │   ├── config.py              # Settings (pydantic-settings)
│   │   ├── schemas.py             # ChatRequest, ChatResponse, HistoryMessage
│   │   ├── security.py            # require_internal_key
│   │   ├── log_setup.py           # JSON logs, request id, secret redaction
│   │   ├── chat_loop.py           # ChatLoop, collect_product_ids()
│   │   ├── llm_gateway.py         # LlmGateway, AnthropicGateway, LlmResponse
│   │   ├── tools_gateway.py        # ToolsGateway, ToolResult, ToolSystemError
│   │   ├── prompt_builder.py      # FIXED_RULES, build_system()
│   │   ├── markers.py             # extract_products()
│   │   └── messages.py            # fixed Hebrew messages
│   ├── dev/fake_server.py         # fixed /tools/* responses, local only, until the server exists (D-65)
│   ├── tests/                     # pytest: fakes.py, unit tests, eval/
│   ├── pytest.ini
│   ├── requirements.txt
│   └── requirements-dev.txt
└── client/                        # Angular (D-27, D-64)
    └── src/app/                   # App, CatalogPage, ChatPanel, MessageBubble, ProductCard,
                                   # WaitingIndicator, CatalogApi, ChatApi, models
```

---

## 4. ‏.NET Backend

> **שימו לב:** הסעיף הזה נכתב לפני D-67, ובו פרויקט אחד (`Shop.Api`). המבנה הנכון הוא ארבעה פרויקטים, ‏Shop.Domain, ‏Shop.Services, ‏Shop.Infrastructure ו-Shop.Api (D-66 עד D-69). את הסידור המלא לפי הפרויקטים עושים בכרטיס 0.4. עד אז, שמות המחלקות כאן הם הצעה (P-04).

### 4.1 תצורה *(P-02, ‏P-06)*
- ‏.NET 10, ‏ASP.NET Core עם Controllers, ‏EF Core עבור SQL Server.
- כל התצורה מגיעה ממשתני סביבה (טבלה בסעיף 8). אין סודות בקוד או ב-`appsettings.json`.
- **CORS** פתוח רק למקור של Angular *(P-10)*.
- **הגבלת קצב** עם ה-rate limiter המובנה: מדיניות fixed-window של 20 בקשות בדקה לכל כתובת IP, רק על `/api/chat` (D-20). כשחורגים מוחזר 429 *(P-12)*.
  - **הערה ל-Cloud Run:** את ה-IP של הלקוח צריך לקרוא מ-`X-Forwarded-For`, כלומר להפעיל Forwarded Headers.

### 4.2 נתונים (D-04, ‏D-05, ‏D-11, ‏D-17)
- הישויות והאילוצים מופיעים ב-[ARCHITECTURE.md §3](ARCHITECTURE.md#3-מודל-נתונים-er).
- **VECTOR:** הממד נקבע לפי O-05. דרך המיפוי ב-EF Core נקבעת לפי O-04. אם אין תמיכה ישירה, השאילתה הווקטורית נכתבת ב-SQL גולמי, ושאר הקוד נשאר ב-LINQ.
- **`StoreSettings`** מאוכלסת מתוך `SeedData.json` *(מפתחות לפי P-17)*.

### 4.3 טעינת נתוני דמו (D-07, ‏P-14)
`SeedDataLoader.RunAsync()` רץ ב-`Program.cs` לפני `app.Run()`:
1. ‏`Database.MigrateAsync()`.
2. אם `Products` לא ריקה, יוצאים.
3. קוראים את `SeedData.json`. הפורמט מופיע בסעיף 11.
4. מכניסים את טבלאות העזר ואת `StoreSettings`.
5. ממפים את השמות במוצרים למזהים. **שם לא מוכר זורק חריגה עם הודעה ברורה, והשרת לא עולה.**
6. מחשבים embeddings לכל המוצרים בקריאה אחת (batch) ל-Cohere *(P-13: שם, תיאור, קטגוריה וקהל)*.
7. מכניסים Products, ‏ProductVariants ו-ProductImages, בטרנזקציה אחת.

### 4.4 ‏`IPriceCalculator`: המקום האחד למחיר (D-06)
- `decimal GetDisplayPrice(Product p)` מחזיר בשלב הזה את `p.Price`.
- **כל** מחיר שיוצא מ-.NET עובר דרכו: פלט שני ה-Tools, הכרטיסים וחישוב `overBy` בחלופות.
- **סינון המחיר ב-SQL** משתמש כרגע בעמודה `Price`. בהוספת מבצע, יש לעדכן גם את תנאי הסינון. זה מתועד בהערה ליד השאילתה, כדי שלא ייווצר מקום שני בלי שמישהו ישים לב. *(P: אפשרות מתקדמת יותר היא `Expression<Func<Product, decimal>>` אחד שמשמש גם לסינון וגם להצגה. נחליט במימוש.)*

### 4.5 ה-Tools (D-10, ‏D-12)

**`ITool`**
```csharp
public interface ITool
{
    string Name { get; }               // "search_products"
    string Description { get; }        // English, for the model
    object InputSchema { get; }        // handwritten JSON schema (D-12)
    Type InputType { get; }            // used by the schema-sync unit test
    Task<object> ExecuteAsync(JsonElement input, CancellationToken ct);
}
```
- **`ToolRegistry`** מקבל את כל ה-`ITool` דרך DI. הוא מחזיר את רשימת הסכמות, ומריץ Tool לפי שם. שם לא מוכר מחזיר 404.
- **הוספת Tool חדש** = מחלקה אחת שמממשת `ITool`, ורישום אחד ב-DI. ‏Python לא משתנה (D-12). זה התרגול לראיון (סעיף 12).

**`SearchProductsTool`**
- **קלט:** `SearchProductsInput(string? Category, string? Audience, string? Size, string? Color, decimal? MaxPrice, string? Text, string[]? Strict, int? Limit)`.
- **שלבים:**
  1. ולידציה של `Strict` (רק `size`, ‏`price`, ‏`color`) ושל `Limit` (1 עד 10, ברירת מחדל 5, *P-08*).
  2. ‏`CatalogValueResolver` מתרגם שמות למזהים. ערך לא מוכר זורק `ToolValidationException(INVALID_VALUE, field, allowed)`.
  3. ‏`ProductSearchService.SearchAsync(criteria)`.
- **תיאור למודל (טיוטה, P-15):**
  > Search the store catalog. Use exact values from the valid-values list in the system prompt. Only products with stock > 0 for the requested size/color are returned. Put constraints the customer insisted on in `strict`. If there are no matches, `alternatives` explains what was relaxed.

**`ProductSearchService.SearchAsync`**: שאילתה אחת, בפסאודו-SQL:
```sql
SELECT TOP (@limit) p.*
FROM Products p
WHERE (@categoryId IS NULL OR p.CategoryId = @categoryId)
  AND (@audienceId IS NULL OR p.AudienceId = @audienceId)
  AND (@maxPrice   IS NULL OR p.Price <= @maxPrice)        -- see 4.4 note
  AND EXISTS (SELECT 1 FROM ProductVariants v
              WHERE v.ProductId = p.Id AND v.Stock > 0
                AND (@sizeId  IS NULL OR v.SizeId  = @sizeId)
                AND (@colorId IS NULL OR v.ColorId = @colorId))
ORDER BY
  CASE WHEN @queryVector IS NULL THEN 0
       ELSE VECTOR_DISTANCE('cosine', p.Embedding, @queryVector) END,
  p.Price                                                  -- P: default order
```
- ‏`@queryVector` מחושב ב-`IEmbeddingService.EmbedQueryAsync(text)` **רק** כשנשלח `Text` (D-08, ‏P-14).
- **בפלט:** `availableSizes` ו-`availableColors` לכל מוצר, רק עם מלאי גדול מ-0, והמחיר דרך `IPriceCalculator`.
- אם אין שורות, `AlternativesFinder.FindAsync` (סעיף 4.6).
- תמיד מוחזר `checkedAt = DateTime.UtcNow`.

**`GetProductDetailsTool`**
- **קלט:** `GetProductDetailsInput(int ProductId)`.
- מוצר לא קיים זורק `ToolValidationException(NOT_FOUND, "productId")`.
- **פלט:** פרטי המוצר, `variants` (כולל מלאי 0, כדי שהמודל יוכל לומר "אזל") ו-`checkedAt`. הפורמט ב-[API.md](API.md).

### 4.6 ‏`AlternativesFinder` (D-11, ‏P-17, ‏P-18)
- **הגדרות:** `ISettingsService.GetAlternativeSettingsAsync()` מחזיר `(PriceTolerancePercent, SizeStep, PerType)`, ונקרא **בכל** חיפוש. כך שינוי במסד נכנס לתוקף מיד.
- **שלושה ניסיונות**, כל אחד מרפה תנאי אחד, וכל אחד מדולג אם התנאי לא נשלח או מופיע ב-`strict`:

| reason | מה מורפה | מה נשאר |
|--------|----------|---------|
| `SIZE_NEARBY` | מידה ב-`SortOrder` בטווח ±`SizeStep` (לא כולל המידה המבוקשת) | כל השאר, כולל צבע ומחיר |
| `PRICE_ABOVE_MAX` | מחיר בין `maxPrice` ל-`maxPrice × (1 + tolerance/100)`. בפלט `overBy` | כל השאר |
| `OTHER_COLOR` | צבע שונה מהמבוקש | כל השאר, כולל מידה ומחיר |

- קטגוריה וקהל נשמרים תמיד, ומלאי גדול מ-0 נדרש תמיד.
- מכל סוג לוקחים עד `PerType` תוצאות, לפי סדר המחיר *(P)*.
- **מקרה קצה:** מוצר יכול להופיע בשני סוגים (למשל גם `SIZE_NEARBY` וגם `OTHER_COLOR`). זה תקין, כי כל חלופה מסבירה ויתור אחר.

### 4.7 ‏`/api/chat`: ‏`ChatService.HandleAsync` (D-15, ‏D-17, ‏D-20)
1. ולידציה: `sessionId` הוא UUID, ו-`message` באורך 1 עד 500 אחרי חיתוך רווחים. אחרת 400.
2. ‏`ChatHistoryStore.GetRecentAsync(sessionId, HistoryLimit)`: עד 10 הודעות (D-17), מהישנה לחדשה.
3. ‏`IAiServiceClient.ChatAsync(history, message)` עם `X-Internal-Key`. כישלון או 5xx מחזירים 503 `AI_UNAVAILABLE` *(P-16)*.
4. שמירת הודעת המשתמש ושמירת `replyWithMarkers` כהודעת העוזר.
   - *(P)*: שומרים גם כש-`outcome` אינו `ok`, כדי שההיסטוריה תשקף את מה שהלקוח ראה.
5. ‏`ProductCardBuilder.BuildAsync(productIds)`: שליפה מהמסד, מחיר דרך `IPriceCalculator`, תמונה דרך `ImageSelector` (עם `colorId = null`, כי כרגע יש רק תמונות כלליות, D-05), ומידות וצבעים זמינים. הכרטיסים לפי סדר `productIds`.
6. החזרת `{ reply, products }`.

### 4.8 ‏`/tools/*` (D-12, ‏D-13, ‏D-19)
- ‏`InternalKeyMiddleware`: לכל נתיב שמתחיל ב-`/tools`, בודק את `X-Internal-Key` מול `INTERNAL_API_KEY`, בהשוואה בזמן קבוע (`CryptographicOperations.FixedTimeEquals`). אם לא תואם, 401.
- ‏`ToolsController.ExecuteAsync`: ‏`ToolValidationException` מתורגמת ל-400 עם `{error, field, message, allowed}`. כל חריגה אחרת מחזירה 500 **בלי פרטים פנימיים**, ונרשמת ללוג.
- ‏`GET /tools/facets`: ‏`FacetsService` שולף שמות מארבע טבלאות העזר. המידות ממוינות לפי `SortOrder`.

### 4.9 לוגים ב-server (D-43, ‏D-47)
- **מזהה בקשה:** ה-server קורא את `X-Request-Id` שה-client יצר, ומצרף אותו לכל שורת לוג של הבקשה. הוא שולח אותו כמו שהוא ל-ai-service ב-`POST /chat`. בקריאות ל-`/tools/*`, ‏ai-service שולח את אותו מזהה, וה-server רושם אותו.
  - *(P)* כשהכותרת חסרה, ה-server יוצר מזהה חדש ורושם אזהרה, כמו ב-ai-service (D-53).
- **מה נרשם:**
  - כל בקשה ותשובה, כולל הגוף, הסטטוס ומשך הזמן
  - השאילתות שהורצו
  - החלופות שחושבו, ולמה (קוד ה-`reason`)
  - הקריאות ל-Cohere
- **פורמט:** ‏JSON מובנה ל-stdout. מקומית הוא מוצג בטרמינל של docker compose, ובענן הוא נכנס ל-Cloud Logging.
- **סודות:** הערכים של `X-Internal-Key` ושל מפתח Cohere מוסתרים בלוג. כל השאר, כולל תוכן השיחות, נשמר במלואו (D-43).
- הלוגים ב-ai-service: סעיף 5.8. ב-client: ‏`ChatApi` יוצר את המזהה (סעיף 6).

---

## 5. ‏Python AI Service (D-50 עד D-60)

> הפירוק לקבצים אושר בשלב ב' (D-50). השכבה **אסינכרונית** (D-51). הכללים לעבודה בשכבה נמצאים ב-[ai-service/CLAUDE.md](../ai-service/CLAUDE.md) (D-60).

### 5.0 מבנה ותלויות (D-50)
```
main.py ──► security.py, log_setup.py, config.py
   └──► ChatLoop (chat_loop.py)
           ├──► LlmGateway   (llm_gateway.py)   ──► Anthropic API
           ├──► ToolsGateway  (tools_gateway.py)  ──► server /tools/*
           ├──► build_system (prompt_builder.py)
           ├──► extract_products (markers.py)
           └──► fixed messages (messages.py)
```
- ‏`ChatLoop` מקבל את התלויות שלו **בבנאי**. בבדיקות מעבירים לו `FakeLlm` ו-`FakeToolsGateway`.
- רק `llm_gateway.py` מייבא את `anthropic`.

### 5.1 ‏`config.py` (D-56, ‏D-14, ‏D-02)
```python
class Settings(BaseSettings):
    anthropic_api_key: SecretStr
    internal_api_key: SecretStr
    backend_url: str
    llm_provider: str = "anthropic"
    llm_model: str = "claude-haiku-5-5"
    llm_max_tokens: int = 4096
    llm_effort: str = "medium"
    llm_timeout_seconds: float = 30
    llm_input_price_per_mtok: float = 0.10
    llm_output_price_per_mtok: float = 0.50
    max_tool_calls: int = 5
    tool_timeout_seconds: float = 5
    log_level: str = "INFO"

def get_settings() -> Settings      # created once at startup
```
- ערך חובה חסר מפיל את השירות בעלייה.
- הסודות מוגדרים כ-`SecretStr`, כך שהם מוצגים כ-`**********` בכל הדפסה (D-53).

### 5.2 ‏`schemas.py`, ‏`security.py`, ‏`main.py`
```python
class HistoryMessage(BaseModel):
    role: Literal["user", "assistant"]
    content: str

class ChatRequest(BaseModel):
    history: list[HistoryMessage]
    message: str

class ChatResponse(BaseModel):
    reply: str
    reply_with_markers: str = Field(alias="replyWithMarkers")
    product_ids: list[int] = Field(alias="productIds")
    outcome: Literal["ok", "tool_failure", "limit_reached", "llm_incomplete"]
```
- ‏camelCase דרך כינוי (alias) מפורש לכל שדה (D-50).

```python
# security.py
async def require_internal_key(x_internal_key: str | None = Header(None),
                               settings: Settings = Depends(get_settings)) -> None
    # hmac.compare_digest; HTTPException(401) on mismatch (D-19)

# main.py: wiring only
truststore.inject_into_ssl()                     # always, at startup (D-58)
app = FastAPI(lifespan=...)                      # builds ToolsGateway, gateway, ChatLoop once

@app.middleware("http")
async def log_requests(request, call_next)       # request id + body/status/duration (D-53)

def get_chat_loop() -> ChatLoop                  # overridable in tests

@app.post("/chat", dependencies=[Depends(require_internal_key)])
async def chat(req: ChatRequest, loop: ChatLoop = Depends(get_chat_loop)) -> ChatResponse

@app.get("/health")
async def health() -> dict                       # {"status": "ok"}
```
- כשל מול Anthropic לא נתפס, ולכן FastAPI מחזיר 500, וה-server מתרגם ל-503 (D-54).

### 5.3 ‏`chat_loop.py` (D-09, ‏D-13, ‏D-14, ‏D-15, ‏D-55, ‏D-57)
```python
class ChatLoop:
    def __init__(self, llm: LlmGateway, tools: ToolsGateway, settings: Settings): ...
    async def run(self, history: list[HistoryMessage], message: str) -> ChatResponse: ...

def collect_product_ids(tool_result: dict) -> set[int]
    # productId from matches[], alternatives[], or top-level (get_product_details)
```
התרשים ב-[ARCHITECTURE.md §9](ARCHITECTURE.md#9-לולאת-ה-tools-ב-python). בפסאודו-קוד:
```python
try:
    tools = await self.tools.get_schemas()          # cached after first success (D-12)
    facets = await self.tools.get_facets()          # every request (D-09)
except ToolSystemError:
    return fixed(TOOL_FAILURE, "tool_failure")      # model never called (D-57)
system = build_system(facets)                       # fixed rules first, facets last
messages = [*history_as_messages, {"role": "user", "content": message}]
allowed_ids, tool_calls = set(), 0

while True:
    resp = await self.llm.complete(system, messages, tools)
    if resp.stop_reason in ("max_tokens", "refusal"):
        return fixed(LLM_INCOMPLETE, "llm_incomplete")            # D-55
    if not resp.tool_calls:
        m = extract_products(resp.text, allowed_ids)
        return ChatResponse(reply=m.clean_text, reply_with_markers=m.marked_text,
                            product_ids=m.product_ids, outcome="ok")
    messages.append({"role": "assistant", "content": resp.raw_content})  # unchanged (D-57)
    results = []
    for call in resp.tool_calls:                    # sequential, each counted (D-57)
        tool_calls += 1
        if tool_calls > self.settings.max_tool_calls:
            return fixed(LIMIT_REACHED, "limit_reached")
        try:
            r = await self.tools.call(call.name, call.input)
        except ToolSystemError:
            return fixed(TOOL_FAILURE, "tool_failure")             # model not called again
        allowed_ids |= collect_product_ids(r.content)
        results.append(tool_result_block(call.id, r.content, is_error=r.is_error))
    messages.append({"role": "user", "content": results})          # one message per round
```
- בסוף כל בקשה נרשמת שורת סיכום: הטוקנים מכל הסבבים, העלות המשוערת, ה-`outcome` ומספר הקריאות (D-53).

### 5.4 ‏`prompt_builder.py`: טיוטת פרומפט המערכת *(P-15)*
```python
FIXED_RULES: str
def build_system(facets: dict) -> str     # FIXED_RULES + valid-values lists at the end (D-09)
```
החלק הקבוע מגיע ראשון, והרשימות בסוף (D-09). זו טיוטה ראשונה, שתכויל מול סט ההערכה:
```text
You are the shopping assistant of an online fashion store. Always answer in Hebrew.

Facts:
- Prices, stock, sizes and colors may come ONLY from tool results in THIS turn.
  Never state them from memory or from earlier messages: earlier messages may be
  out of date. Before answering about availability or price, call a tool.
- If a tool returns no matches, say so in your FIRST sentence, then present the
  alternatives and say exactly what differs (nearby size / price above budget /
  other color).
- Never invent products. Recommend only products returned by a tool.

Tools:
- Use exact values from the valid-values lists below.
- Put constraints the customer insisted on ("not a shekel more") in `strict`.
- For follow-up questions about a product already shown, use get_product_details.

Product markers:
- Immediately after every product name you mention, write its marker [P<id>],
  e.g. "Cloud Runner [P12]". Use only ids from tool results.

Scope:
- Only help with shopping in this store. For anything else, politely say you can
  help with finding items in the store.

Valid values:
categories: {categories}
audiences: {audiences}
colors: {colors}
sizes: {sizes}
```

### 5.5 ‏`markers.py`: ‏`extract_products(text, allowed_ids)` (D-15, ‏D-17)
```python
MARKER = re.compile(r"\s*\[P(\d+)\]")

@dataclass
class MarkerResult:
    product_ids: list[int]
    clean_text: str
    marked_text: str

def extract_products(text: str, allowed_ids: set[int]) -> MarkerResult
```
- ‏`product_ids`: מזהים מתוך הטקסט שנמצאים ב-`allowed_ids`, בלי כפילויות, לפי סדר ההופעה.
- ‏`clean_text`: הטקסט בלי שום סימון. **זה מה שהלקוח רואה.**
- ‏`marked_text`: הטקסט עם הסימונים התקינים בלבד (סימונים לא תקינים נמחקו). **זה מה שנשמר בהיסטוריה.**

**מקרי בדיקה חובה:** סימון כפול, מזהה שאינו ב-`allowed_ids`, טקסט בלי סימונים, סימון בסוף משפט לפני נקודה, וסימון שבור (`[P 12]`) שלא נתפס.

### 5.6 ‏`tools_gateway.py` (D-12, ‏D-13, ‏D-14, ‏D-19, ‏D-52)
```python
@dataclass
class ToolResult:
    content: dict
    is_error: bool

class ToolSystemError(Exception): ...

class ToolsGateway:
    def __init__(self, settings: Settings, http: httpx2.AsyncClient | None = None): ...
    async def get_schemas(self) -> list[dict]     # cached after first success
    async def get_facets(self) -> dict            # every request
    async def call(self, name: str, input: dict) -> ToolResult
```
- ‏`httpx2.AsyncClient` עם `timeout = TOOL_TIMEOUT_SECONDS`. כל קריאה נשלחת עם `X-Internal-Key` ועם `X-Request-Id` (D-53).
- **מיפוי התשובות:**
  - 200 מחזיר `ToolResult(content, is_error=False)`.
  - 400 מחזיר `ToolResult(content=body, is_error=True)`.
  - 401, ‏404, ‏5xx, ‏timeout או שגיאת רשת זורקים `ToolSystemError`.
- כל קריאה נרשמת בלוג עם הקלט, הפלט, הסטטוס ומשך הזמן (D-53).
- הפרמטר `http` אופציונלי. בבדיקות מעבירים לקוח עם `httpx2.MockTransport`.

### 5.7 ‏`llm_gateway.py` (D-02, ‏D-56)
```python
@dataclass
class ToolCall:
    id: str
    name: str
    input: dict

@dataclass
class LlmUsage:
    input_tokens: int
    output_tokens: int
    cache_read_tokens: int
    cache_write_tokens: int

@dataclass
class LlmResponse:
    stop_reason: str
    text: str
    tool_calls: list[ToolCall]
    raw_content: list
    usage: LlmUsage

class LlmGateway(ABC):
    @abstractmethod
    async def complete(self, system: str, messages: list, tools: list) -> LlmResponse: ...

class AnthropicGateway(LlmGateway):
    def __init__(self, settings: Settings): ...   # AsyncAnthropic(timeout=LLM_TIMEOUT_SECONDS)

def create_gateway(settings: Settings) -> LlmGateway          # by LLM_PROVIDER
def estimate_cost_usd(usage: LlmUsage, settings: Settings) -> float
```
- ‏`AnthropicGateway` שולח `model = LLM_MODEL`, ‏`max_tokens = LLM_MAX_TOKENS` ו-`output_config.effort = LLM_EFFORT`.
- הוא מתרגם את התשובה ל-`LlmResponse`: ‏`text` מאחד את בלוקי הטקסט, ‏`tool_calls` מכיל את בלוקי ה-`tool_use`, ו-`raw_content` הוא התוכן המקורי, כולל בלוקי thinking.
- כל סבב נרשם בלוג עם הפרומפט המלא, התשובה הגולמית והטוקנים (D-53).

### 5.8 ‏`log_setup.py` (D-47, ‏D-53)
```python
request_id_var: ContextVar[str]
class RequestIdFilter(logging.Filter): ...        # adds requestId to every record
class SecretRedactingFilter(logging.Filter): ...  # secret values + secret headers -> ***
def configure_logging(settings: Settings) -> None # python-json-logger to stdout
```
```
.NET --POST /chat (X-Request-Id: abc)--> middleware: request_id_var.set("abc")
    every log line: "requestId": "abc"
    ToolsGateway --> server: X-Request-Id: abc
missing header --> uuid4 + warning
```

### 5.9 בדיקות (D-50, ‏D-51)
- ‏**`tests/fakes.py`:** ‏`FakeLlm(scripted: list[LlmResponse])` רושם כל קריאה. ‏`FakeToolsGateway(results, facets)` מחזיר תוצאה או זורק חריגה לפי שם ה-Tool.
- בדיקות אסינכרוניות רצות עם `@pytest.mark.anyio`.
- **קובץ בדיקה לכל קובץ קוד:**
  - `test_chat_loop.py`
  - `test_markers.py`
  - `test_tools_gateway.py` (עם `MockTransport`)
  - `test_prompt_builder.py`
  - `test_anthropic_gateway.py` (אובייקט `Message` שנבנה ידנית)
  - `test_api.py` (עם `TestClient` ו-`dependency_overrides`)
  - `test_logging.py`
- ‏`tests/eval/` מסומן `eval`. ב-`pytest.ini` מוגדר `-m "not eval"` כברירת מחדל.

---

## 6. ‏Angular Frontend (D-63, ‏D-64)

> המבנה מאושר. הפרטים שמסומנים *P* עדיין פתוחים (כרטיס 0.3).
> התרשים ב-ARCHITECTURE §6.

- **תצוגה:** ‏`dir="rtl"` ו-`lang="he"` ב-`index.html`. רכיבים עצמאיים (standalone) ו-signals. בלי ספריית UI ובלי Router.
- **`App`:** מעטפת בלבד: כותרת, ‏`CatalogPage` ו-`ChatPanel`.
- **`CatalogPage`:** ב-`ngOnInit` קורא ל-`CatalogApi.getProducts()`, ומציג רשת של `ProductCard`. מצבי טעינה ושגיאה מוצגים כטקסט.
- **`ChatPanel`:** חלון בצד שמאל של המסך (`position: fixed`), שנפתח ונסגר עם `toggle()`. ‏`send(text)`:
  1. מוסיף את הודעת המשתמש לרשימה.
  2. ‏`isWaiting.set(true)`.
  3. קורא ל-`ChatApi.send(sessionId, text)`.
  4. בהצלחה, מוסיף את הודעת העוזר עם `products`. בשגיאה, מוסיף הודעת מערכת עם `errorMessageFor(error)`.
  5. ‏`isWaiting.set(false)`.
  - כפתור השליחה מושבת בזמן ההמתנה ובהודעה ריקה.
  - שדה הקלט מוגבל ל-500 תווים, עם מונה.
  - ‏`sessionId`: ‏`crypto.randomUUID()`. האם נשמר ב-`sessionStorage` *(P-09, פתוח)*.
- **`ChatApi.send(sessionId, message)`:** ‏`POST {apiBaseUrl}/api/chat`, עם `X-Request-Id` חדש לכל שליחה (D-47). המקור של `apiBaseUrl` *(P, פתוח)*.
- **`CatalogApi.getProducts()`:** ‏`GET {apiBaseUrl}/api/products` *(P-28)*.
- **`errorMessageFor(error)`:** אם השרת החזיר `message` (‏400, ‏429, ‏503) מציגים אותו (D-34). אחרת, הודעה כללית *(P, נוסח פתוח)*.
- **`WaitingIndicator`:** טקסטים לפי זמן, בניסוח שתמיד נכון (D-16), לפי ARCHITECTURE §6.
- **`ProductCard`:** תמונה, שם, מחיר עם "₪", מידות זמינות וצבעים זמינים. אותו רכיב בקטלוג ובצ'אט. ‏**כל התוכן מוצג כטקסט, בלי `innerHTML`.**
- **`MessageBubble`:** טקסט, ואחריו כרטיסים. ההודעות של המשתמש מיושרות לצד אחד, ושל העוזר לצד השני.

---

## 7. הודעות קבועות *(P-16, הנוסח טעון אישור)*

| מפתח | איפה | נוסח (טיוטה) |
|------|------|---------------|
| `TOOL_FAILURE` | Python, ‏`outcome=tool_failure` | "לא הצלחתי לבדוק את המלאי כרגע. נסו שוב בעוד רגע." |
| `LIMIT_REACHED` | Python, ‏`outcome=limit_reached` | "לא הצלחתי להשלים את הבדיקה. אפשר לנסח את הבקשה בצורה פשוטה יותר?" |
| `LLM_INCOMPLETE` | Python, ‏`outcome=llm_incomplete` (D-55) | "לא הצלחתי להשלים את התשובה. נסו לנסח את השאלה שוב." |
| `RATE_LIMITED` | ‏.NET, 429 | "נשלחו הרבה הודעות בזמן קצר. נסו שוב בעוד דקה." |
| `MESSAGE_TOO_LONG` | ‏.NET, 400 | "ההודעה ארוכה מדי (עד 500 תווים)." |
| `AI_UNAVAILABLE` | ‏.NET, 503 | "העוזר לא זמין כרגע. נסו שוב בעוד רגע." |

---

## 8. משתני סביבה

| שירות | משתנה | ברירת מחדל | מקור |
|-------|-------|-------------|------|
| .NET | `ConnectionStrings__Default` | — | Secret Manager, ‏P-22 |
| .NET | `AiService__BaseUrl` | — | |
| .NET | `INTERNAL_API_KEY` | — | Secret Manager, ‏D-19 |
| .NET | `Cohere__ApiKey` | — | Secret Manager |
| .NET | `Cohere__Model` | לפי O-05 | |
| .NET | `Cors__AllowedOrigin` | — | P-10 |
| .NET | `Chat__HistoryLimit` | `10` | D-17 |
| .NET | `RateLimit__PermitPerMinute` | `20` | D-20 |
| .NET | `Chat__MaxMessageLength` | `500` | D-20 |
| Python | `ANTHROPIC_API_KEY` | — | Secret Manager |
| Python | `LLM_PROVIDER` | `anthropic` | D-02 |
| Python | `LLM_MODEL` | `claude-haiku-5-5` | D-02 |
| Python | `BACKEND_URL` | — | |
| Python | `INTERNAL_API_KEY` | — | Secret Manager, ‏D-19 |
| Python | `MAX_TOOL_CALLS` | `5` | D-14 |
| Python | `TOOL_TIMEOUT_SECONDS` | `5` | D-14 |
| Python | `LLM_MAX_TOKENS` | `4096` | D-56 |
| Python | `LLM_EFFORT` | `medium` | D-56 |
| Python | `LLM_TIMEOUT_SECONDS` | `30` | D-56 |
| Python | `LLM_INPUT_PRICE_PER_MTOK` | `0.10` | D-56 |
| Python | `LLM_OUTPUT_PRICE_PER_MTOK` | `0.50` | D-56 |
| Python | `LOG_LEVEL` | `INFO` | D-53 |
| Angular | `apiBaseUrl` (קובץ תצורה) | — | P |

ההגדרות העסקיות (אחוז המחיר, צעד המידה ומספר החלופות לכל סוג) **אינן** משתני סביבה. הן יושבות ב-`StoreSettings` במסד (D-11, ‏D-14).

---

## 9. הרצה מקומית (D-03, ‏P-01)
- ‏`cp .env.example .env`, ממלאים מפתחות, ואז `docker compose up --build`.
- ‏`sqlserver`: האימג' `mcr.microsoft.com/mssql/server:2025-latest`, ‏`MSSQL_PID=Express`, ‏`ACCEPT_EULA=Y`, עם healthcheck. השירות `backend` מחכה שהמסד יהיה תקין.
- **מאחורי נטפרי** (במחשב של המשתמש): ייתכן שיידרשו תעודות בבניית האימג'ים ובקריאות היוצאות. ב-Python משתמשים ב-truststore. אם יידרש משהו בבנייה, נפתור כשנגיע לזה, בלי לכבות בדיקת תעודות.

## 10. פריסה ל-GCP (D-03, ‏D-19, ‏D-20, ‏P-21 עד P-24)
- Cloud SQL for SQL Server 2025 במהדורת Express. ‏backend מתחבר דרך החיבור המובנה של Cloud Run ל-Cloud SQL *(P)*.
- שלושה שירותי Cloud Run. ל-backend יש `--max-instances=2`.
- הסודות מגיעים מ-Secret Manager כמשתני סביבה.
- תקרת הוצאה של 4 דולר בקונסולה של Anthropic, והתראות תקציב ב-GCP ב-50% וב-90%.
- סקריפט פריסה בהשראת `scripts/gcp/deploy.sh` מ-focus-flow *(P)*.

## 11. פורמט `SeedData.json` (D-07)

```json
{
  "categories": ["נעלי ספורט", "חולצות"],
  "audiences": ["נשים", "גברים", "ילדים"],
  "colors": ["לבן", "שחור", "כחול"],
  "sizes": [
    { "name": "36", "sortOrder": 1 }, { "name": "37", "sortOrder": 2 },
    { "name": "S", "sortOrder": 102 }, { "name": "M", "sortOrder": 103 }
  ],
  "settings": {
    "AlternativePriceTolerancePercent": "15",
    "AlternativeSizeStep": "1",
    "AlternativesPerType": "1"
  },
  "products": [
    {
      "name": "Cloud Runner",
      "description": "...",
      "price": 279,
      "category": "נעלי ספורט",
      "audience": "נשים",
      "image": "assets/products/cloud-runner.jpg",
      "variants": [
        { "size": "37", "color": "לבן", "stock": 3 },
        { "size": "38", "color": "לבן", "stock": 0 }
      ]
    }
  ]
}
```

**התוכן עצמו פתוח (O-01).** כשהוא ייקבע, הוא חייב לכלול את מקרי הקצה של P-20:
- פריט שאזל במידה מסוימת וזמין במידה סמוכה.
- פריט שמחירו כ-10% מעל תקרה נפוצה.
- קטגוריה עם קהל יחיד.

## 12. נקודות הרחבה (הכנה ל"פיצ'ר בזמן אמת" בראיון)

| פיצ'ר אפשרי | מה משנים |
|--------------|----------|
| ‏`check_availability` (D-10) | מחלקה חדשה שמממשת `ITool`, ורישום ב-DI. אפשר לשקול שורה בפרומפט. ‏Python לא משתנה |
| מבצעים (D-06) | מיגרציה עם `SalePrice NULL`, ‏`IPriceCalculator`, תנאי המחיר בשאילתה (4.4), שדה בפלט ה-Tool, ושורה בפרומפט |
| ‏RAG על מידע החנות (D-08) | טבלת קטעים עם VECTOR, טעינה דרך `IEmbeddingService`, ו-Tool בשם `search_store_info` (מחלקה אחת) |
| שינוי אחוז החלופות (D-11) | ‏`UPDATE StoreSettings`, בלי פריסה |
| החלפת מודל (D-02) | משתנה הסביבה `LLM_MODEL` |

## 13. הגדרת "סיום" לכל משימה
- הקוד עובר build ובדיקות.
- כל קובץ חדש כולל הערות בעברית במקומות שלא מובנים מאליהם.
- כל סטייה מה-SPEC נרשמת: החלטה חדשה נכנסת ל-DECISIONS (אחרי אישור), והצעה נכנסת ל-OPEN_ITEMS.
- אם נוסף פריט ל"מה לא הספקתי" או ל"מה הייתי משפר", הוא נרשם ב-DECISIONS תחת "שיפור עתידי".
