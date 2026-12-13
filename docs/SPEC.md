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

## 3. מבנה המאגר *(P-01. ‏server לפי D-71)*

```
/
├── CLAUDE.md
├── README.md                      # בעברית (D-25). נכתב ביום 4
├── docker-compose.yml             # sqlserver, backend, ai-service, client
├── .env.example                   # כל משתני הסביבה, בלי ערכים אמיתיים
├── docs/                          # התיקייה הזו
├── server/                        # .NET (D-27). four projects (D-67, D-71)
│   ├── CLAUDE.md                  # layer rules (D-79)
│   ├── Shop.slnx
│   ├── Shop.Domain/               # entities only, no EF (D-66)
│   │   └── Entities/              # Category, Audience, Color, Size, Product, ProductVariant,
│   │                              # ProductImage, StoreSetting, ChatMessage
│   ├── Shop.Services/             # logic; knows nothing about the database (D-74)
│   │   ├── Interfaces/            # ICatalogRepository, IChatHistoryRepository, ISettingsRepository,
│   │   │                          # IEmbeddingService, IAiServiceClient, IDatabaseHealth, ITool, IPriceCalculator
│   │   ├── Classes/               # ChatService, ProductCardBuilder, ProductSearchService, AlternativesFinder,
│   │   │                          # CatalogValueResolver, FacetsService, SettingsService,
│   │   │                          # PriceCalculator, ImageSelector, ToolRegistry
│   │   ├── Tools/                 # SearchProductsTool(+Input), GetProductDetailsTool(+Input)
│   │   ├── DTOs/                  # request/response records, ProductQuery, CatalogLookups, AlternativeSettings
│   │   ├── Exceptions/            # ToolValidationException, ChatValidationException, AiServiceUnavailableException
│   │   ├── Options/ChatOptions.cs
│   │   └── ErrorMessages.cs       # fixed Hebrew texts
│   ├── Shop.Infrastructure/       # the DAL + external clients
│   │   ├── Data/                  # AppDbContext, Configurations/, Migrations/,
│   │   │                          # SeedDataLoader, SeedDataFile, SeedData.json
│   │   ├── Repositories/          # CatalogRepository, ChatHistoryRepository, SettingsRepository, DatabaseHealth
│   │   ├── Clients/               # CohereEmbeddingService, AiServiceClient
│   │   ├── Options/               # CohereOptions, AiServiceOptions
│   │   └── Extensions/DependencyInjection.cs   # AddInfrastructure()
│   ├── Shop.Api/                  # HTTP only
│   │   ├── Controllers/           # ChatController, ProductsController, ToolsController, HealthController
│   │   ├── Handlers/GlobalExceptionHandler.cs
│   │   ├── Middleware/            # RequestIdMiddleware, InternalKeyMiddleware
│   │   └── Program.cs
│   ├── Shop.Services.Tests/       # xUnit, hand-written fakes (D-78)
│   └── Shop.Infrastructure.Tests/ # xUnit vs Postgres container (shop_test), Category=Integration (D-78, D-99)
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
│   ├── tests/                     # pytest: fakes.py, unit tests, eval/
│   ├── pytest.ini
│   ├── requirements.txt
│   └── requirements-dev.txt
└── client/                        # Angular (D-27, D-64)
    └── src/app/                   # App, CatalogPage, ChatPanel, MessageBubble, ProductCard,
                                   # WaitingIndicator, CatalogApi, ChatApi, models, formatText
```

---

## 4. ‏.NET Backend (D-66 עד D-79)

> הפירוק אושר בכרטיס 0.4 (D-71). הכללים של השכבה ב-`server/CLAUDE.md`.

### 4.0 מבנה ותלויות (D-67, ‏D-71, ‏D-74)
- ארבעה פרויקטים. העץ המלא בסעיף 3 וב-D-71.
- **ההפניות בין הפרויקטים** הן האכיפה היחידה, והקומפיילר לא מאפשר תלות בלי הפניה:

```
Shop.Api  ──►  Shop.Services  ──►  Shop.Domain
    │                ▲
    └──► Shop.Infrastructure ──┘
```

- **העיקרון המרכזי (D-74):** רק `Shop.Infrastructure` ניגש למסד. ‏`Shop.Services` לא יודע איזה מסד יש מתחת, ואין לו הפניה ל-EF Core או ל-SqlClient. ממשקי ה-Repository לא חושפים `IQueryable`, ‏`DbSet`, ‏`Expression` או SQL.
- **ממשקים רק בגבולות (D-72):** מסד, שירותים חיצוניים, ‏`ITool` ו-`IPriceCalculator`. שירותי הלוגיקה הם מחלקות רגילות.

### 4.1 תצורה (D-28, ‏D-29, ‏D-32)
- ‏.NET 10, ‏ASP.NET Core עם Controllers, ‏EF Core עבור SQL Server.
- כל התצורה מגיעה ממשתני סביבה (טבלה בסעיף 8). אין סודות בקוד או ב-`appsettings.json`.
- **CORS** פתוח רק למקור של Angular (D-106).
- **הגבלת קצב** עם ה-rate limiter המובנה: fixed-window של 20 בקשות בדקה לכל כתובת IP, רק על `/api/chat` (D-20). כשחורגים מוחזר 429 בפורמט של D-73, עם `RATE_LIMITED` (D-140).
  - **ב-Cloud Run:** את ה-IP של הלקוח קוראים מ-`X-Forwarded-For`, כלומר מפעילים Forwarded Headers, עם `ForwardLimit = 1` ובלי רשימת proxies ידועים (D-139).
- **חבילות** (כל אחת באישור, בכרטיס שבו היא נדרשת): `Microsoft.EntityFrameworkCore.SqlServer` ו-`Microsoft.EntityFrameworkCore.Design` ב-Infrastructure, ו-xUnit בפרויקטי הבדיקות. בלי AutoMapper, בלי MediatR (D-68) ובלי ספריית mocking (D-78).

### 4.2 ‏Shop.Domain (D-04, ‏D-05, ‏D-17, ‏D-66)
- תיקייה אחת, `Entities/`: ‏`Category`, ‏`Audience`, ‏`Color`, ‏`Size` (עם `SortOrder`), ‏`Product`, ‏`ProductVariant`, ‏`ProductImage`, ‏`StoreSetting`, ‏`ChatMessage`.
- מחלקות C# רגילות, עם navigation properties (למשל `Product.Variants`, ‏`ProductVariant.Size`). **בלי attributes ובלי לוגיקה.**
- **`Product.Embedding` הוא `float[]?`** (D-81). ההמרה לטיפוס הווקטורי של הספק נעשית ב-configuration של `Product` ב-Infrastructure.
- **`ChatMessage.Role` הוא `string`**, עם `"user"` או `"assistant"` (D-82).
- המוסכמות (`= ""`, ‏`null!`, קשרים בכיוון אחד): D-83.

### 4.3 ‏Shop.Services: הממשקים (D-41, ‏D-72, ‏D-74)

```csharp
// גבול מול המסד: רק אובייקטים פשוטים נכנסים ויוצאים
public interface ICatalogRepository
{
    Task<CatalogLookups> GetLookupsAsync(CancellationToken ct);            // categories, audiences, colors, sizes
    Task<List<Product>> SearchAsync(ProductQuery query, CancellationToken ct); // the one search query
    Task<Product?> GetDetailsAsync(int productId, CancellationToken ct);   // with all variants (stock 0 included)
    Task<List<Product>> GetByIdsAsync(IReadOnlyList<int> ids, CancellationToken ct); // for chat cards
    Task<List<Product>> GetAllAsync(CancellationToken ct);                 // for the catalog page
}

public interface IChatHistoryRepository
{
    Task<List<ChatMessage>> GetRecentAsync(Guid sessionId, int count, CancellationToken ct); // oldest first
    Task AddAsync(ChatMessage userMessage, ChatMessage assistantMessage, CancellationToken ct); // one save
}

public interface ISettingsRepository
{
    Task<List<StoreSetting>> GetAllAsync(CancellationToken ct);
}

public interface IDatabaseHealth
{
    Task<bool> CanConnectAsync(CancellationToken ct);
}

// גבול מול שירותים חיצוניים
public interface IEmbeddingService
{
    Task<List<float[]>> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken ct);
    Task<float[]> EmbedQueryAsync(string text, CancellationToken ct);
}

public interface IAiServiceClient
{
    // throws AiServiceUnavailableException on network error, timeout or 5xx (D-34)
    Task<AiChatResultDto> ChatAsync(List<HistoryMessageDto> history, string message,
                                    string requestId, CancellationToken ct);
}

// כמה מימושים
public interface ITool
{
    string Name { get; }               // "search_products"
    string Description { get; }        // English, for the model
    object InputSchema { get; }        // handwritten JSON schema (D-12)
    Type InputType { get; }            // used by the schema-sync unit test
    Task<object> ExecuteAsync(JsonElement input, CancellationToken ct);
}

// המקום האחד למחיר (D-06)
public interface IPriceCalculator
{
    decimal GetDisplayPrice(Product product);
}
```

**`ProductQuery`** (D-74) הוא הקלט היחיד של החיפוש. הוא מתאר **מה** מחפשים, ולא **איך**:
```csharp
public record ProductQuery(
    int? CategoryId, int? AudienceId,
    IReadOnlyList<int>? SizeIds,       // null = any size. alternatives pass the nearby sizes
    int? ColorId, int? ExcludeColorId, // ExcludeColorId is used by OTHER_COLOR
    decimal? MinPriceExclusive, decimal? MaxPrice, // MinPriceExclusive is used by PRICE_ABOVE_MAX
    float[]? QueryVector,              // null = order by price
    int Limit);
```

### 4.4 ‏Shop.Services: המחלקות

**`PriceCalculator : IPriceCalculator`** (D-06)
- `GetDisplayPrice(p)` מחזיר בשלב הזה את `p.Price`.
- **כל** מחיר שיוצא מה-server עובר דרכו: פלט שני ה-Tools, הכרטיסים וחישוב `overBy` בחלופות.
- **פשרה מתועדת (D-74):** סינון המחיר נעשה ב-Repository מול העמודה `Price`. בהוספת מבצע צריך לעדכן גם את `PriceCalculator` וגם את תנאי הסינון ב-`CatalogRepository`. זה כתוב בהערה בשני המקומות.

**`ImageSelector`** (D-05): `Select(images, colorId)` מחזיר תמונה לפי צבע אם יש, ואחרת את התמונה הכללית.

**`CatalogValueResolver`** (D-04, ‏D-13)
- בקריאה הראשונה בבקשה טוען את `GetLookupsAsync()`, ומחזיק את התוצאה עד סוף הבקשה (Scoped).
- `ResolveCategoryIdAsync`, ‏`ResolveAudienceIdAsync`, ‏`ResolveColorIdAsync`, ‏`ResolveSizeAsync` (מחזיר את ה-`Size`, כולל `SortOrder`).
- ערך לא מוכר זורק `ToolValidationException(INVALID_VALUE, field, allowed)`.

**`FacetsService`** (D-09, ‏D-94): `GetAsync()` מחזיר `FacetsDto`. מקבל את `ICatalogRepository` ישירות. המידות לפי `SortOrder`, והשאר לפי שם (`StringComparer.Ordinal`).

**`SettingsService`** (D-11, ‏P-17): `GetAlternativeSettingsAsync()` קורא את `ISettingsRepository` רק בחיפוש שאין בו התאמות (D-103), בלי מטמון, ומחזיר `AlternativeSettings(PriceTolerancePercent, SizeStep, PerType)`. מפתח חסר או ערך לא תקין זורק חריגה, כלומר 500, כי זו תקלת תצורה.

**`ToolRegistry`** (D-12)
- מקבל את כל ה-`ITool` דרך DI (`IEnumerable<ITool>`).
- `GetSchemas()` מחזיר `List<ToolSchemaDto>`, ‏`Exists(name)`, ו-`ExecuteAsync(name, input)`.
- ‏`JsonException` בפענוח הקלט מתורגמת ל-`ToolValidationException(INVALID_VALUE)`.

**`SearchProductsTool : ITool`** (D-10)
- **קלט:** `SearchProductsInput(string? Category, string? Audience, string? Size, string? Color, decimal? MaxPrice, string? Text, string[]? Strict, int? Limit)`.
- **שלבים:**
  1. ולידציה של `Strict` (רק `size`, ‏`price`, ‏`color`, אחרת `INVALID_STRICT`) ושל `Limit` (1 עד 10, ברירת מחדל 5) ו-`MaxPrice` (גדול מ-0). מחוץ לטווח: `INVALID_VALUE` (D-100).
  2. קריאה ל-`ProductSearchService.SearchAsync(input)`.
- **תיאור למודל (טיוטה, P-15):**
  > Search the store catalog. Use exact values from the valid-values list in the system prompt. Only products with stock > 0 for the requested size/color are returned. Use `text` for wishes that have no parameter; it orders results by relevance and never filters, so still send every parameter you know. If `textRanking` is `unavailable`, tell the customer the results are not ordered by their description. Put constraints the customer insisted on in `strict`. If there are no matches, `alternatives` explains what was relaxed.

**`ProductSearchService`** (D-08, ‏D-11)
1. ‏`CatalogValueResolver` מתרגם שמות למזהים.
2. ‏`IEmbeddingService.EmbedQueryAsync(text)` **רק** כשנשלח `Text` (D-119). אם נזרקת `EmbeddingUnavailableException`, ממשיכים בלי וקטור, ו-`textRanking = "unavailable"` (D-115).
3. בונה `ProductQuery` וקורא ל-`ICatalogRepository.SearchAsync`.
4. אם אין שורות, קורא ל-`AlternativesFinder.FindAsync` (סעיף 4.5).
5. ממפה ל-`SearchResultDto`: לכל מוצר `availableSizes` ו-`availableColors` (רק מלאי גדול מ-0), והמחיר דרך `IPriceCalculator`. תמיד `checkedAt = DateTime.UtcNow`, ו-`textRanking` רק כשנשלח `text`.

**`GetProductDetailsTool : ITool`** (D-10)
- **קלט:** `GetProductDetailsInput(int? ProductId)`. חסר: `MISSING_FIELD`. לא קיים: `NOT_FOUND`.
- קורא ל-`ICatalogRepository.GetDetailsAsync`, ומחזיר `ProductDetailsDto`: פרטים, מחיר דרך `IPriceCalculator`, ‏`variants` (כולל מלאי 0, כדי שהמודל יוכל לומר "אזל") ו-`checkedAt`. הפורמט ב-[API.md](API.md).

**`ChatService`** (D-15, ‏D-17, ‏D-20, ‏D-34, ‏D-35)
`HandleAsync(ChatRequestDto request, string requestId)`:
1. ולידציה: `sessionId` הוא UUID, ו-`message` באורך 1 עד `MaxMessageLength` (500) אחרי חיתוך רווחים. אחרת `ChatValidationException` (`INVALID_REQUEST` או `MESSAGE_TOO_LONG`).
2. ‏`IChatHistoryRepository.GetRecentAsync(sessionId, HistoryLimit)`: עד 10 הודעות (D-17), מהישנה לחדשה.
3. ‏`IAiServiceClient.ChatAsync(history, message, requestId)`. כשל זורק `AiServiceUnavailableException`, כלומר 503 `AI_UNAVAILABLE`, ולא נשמר דבר.
4. שמירת הודעת המשתמש ו-`replyWithMarkers` כהודעת העוזר, גם כש-`outcome` אינו `ok` (D-35).
5. ‏`ProductCardBuilder.BuildAsync(productIds)`.
6. מחזיר `ChatResponseDto(reply, products)`.

**`ProductCardBuilder`** (D-05, ‏D-06, ‏D-15, ‏D-76): המקום היחיד שבונה כרטיסים.
- `BuildAsync(ids)`: ‏`GetByIdsAsync`, והכרטיסים לפי סדר ה-`ids`.
- `BuildCatalogAsync()`: ‏`GetAllAsync`, כל המוצרים, בלי עימוד.
- בשניהם: מחיר דרך `IPriceCalculator`, תמונה דרך `ImageSelector` (עם `colorId = null`, כי כרגע יש רק תמונות כלליות), ומידות וצבעים עם מלאי גדול מ-0.

**`ErrorMessages`:** הנוסחים הקבועים בעברית שה-server מחזיר (סעיף 7).

### 4.5 ‏`AlternativesFinder` (D-11, ‏D-74, ‏P-17, ‏P-18)
- **הגדרות:** `SettingsService.GetAlternativeSettingsAsync()`, רק כשאין התאמות (D-103), ובכל פעם מחדש. כך שינוי במסד נכנס לתוקף מיד.
- **לא ניגש למסד בעצמו.** הוא מחליט מה להרפות, מחשב טווחים, ובונה `ProductQuery` חדש לכל ניסיון. ה-Repository רק מריץ.
- **שלושה ניסיונות**, כל אחד מרפה תנאי אחד, וכל אחד מדולג אם התנאי לא נשלח או מופיע ב-`strict`:

| reason | מה מורפה | איך זה נראה ב-`ProductQuery` | מה נשאר |
|--------|----------|-------------------------------|---------|
| `SIZE_NEARBY` | מידה ב-`SortOrder` בטווח ±`SizeStep` (לא כולל המידה המבוקשת) | `SizeIds` = המידות הסמוכות (מתוך `CatalogLookups`) | כל השאר, כולל צבע ומחיר |
| `PRICE_ABOVE_MAX` | מחיר בין `maxPrice` ל-`maxPrice × (1 + tolerance/100)`. בפלט `overBy` | `MinPriceExclusive = maxPrice`, ‏`MaxPrice` = התקרה החדשה | כל השאר |
| `OTHER_COLOR` | צבע שונה מהמבוקש | `ColorId = null`, ‏`ExcludeColorId` = הצבע המבוקש | כל השאר, כולל מידה ומחיר |

- קטגוריה וקהל נשמרים תמיד, ומלאי גדול מ-0 נדרש תמיד.
- מכל סוג לוקחים עד `PerType` תוצאות (`Limit = PerType`), לפי סדר המחיר *(P)*.
- **מקרה קצה:** מוצר יכול להופיע בשני סוגים (למשל גם `SIZE_NEARBY` וגם `OTHER_COLOR`). זה תקין, כי כל חלופה מסבירה ויתור אחר.
- כל חלופה שחושבה נרשמת בלוג, עם קוד ה-`reason` (D-47).

### 4.6 ‏Shop.Infrastructure (D-07, ‏D-32, ‏D-66, ‏D-74)

**`Data/`**
- **`AppDbContext`:** ‏`DbSet` לכל ישות. ‏`OnModelCreating` רק מפעיל את ה-configurations.
- **`Configurations/`:** ‏`IEntityTypeConfiguration` לכל ישות: מפתחות, אינדקסים, ‏UNIQUE, ‏CHECK ו-VECTOR (D-66). האילוצים ב-[ARCHITECTURE.md §3](ARCHITECTURE.md#3-מודל-נתונים-er).
- **`Migrations/`:** נוצרות עם `dotnet ef`.
- **`SeedDataLoader.RunAsync()`** (D-07, ‏P-13, ‏P-14): רץ ב-`Program.cs` לפני `app.Run()`:
  1. ‏`Database.MigrateAsync()`.
  2. אם `Products` לא ריקה, יוצאים.
  3. קוראים את `SeedData.json`, שמוטמע ב-dll (D-93), לתוך `SeedDataFile`. הפורמט בסעיף 11.
  4. בונים בזיכרון את טבלאות העזר ואת `StoreSettings`, ומילון של שם לישות לכל טבלת עזר.
  5. בונים את המוצרים, הווריאנטים והתמונות, עם הישויות מהמילונים (D-93). **שם לא מוכר זורק חריגה עם הודעה ברורה, והשרת לא עולה.**
  6. **בכל עלייה** (גם כשהמסד לא ריק): מוצרים עם `Embedding = NULL` מקבלים embedding בקריאה אחת ל-`IEmbeddingService.EmbedDocumentsAsync`. הטקסט: `BuildEmbeddingText`, שם, תיאור, קטגוריה וקהל (D-119). ‏Cohere לא זמין: אזהרה, והשרת עולה (D-115).
  7. ‏`SaveChangesAsync` אחד שומר הכול, כטרנזקציה אחת (D-93).

**`Repositories/`**
- **`CatalogRepository : ICatalogRepository`**. השאילתה של `SearchAsync`, בפסאודו-SQL:
```sql
SELECT p.*
FROM Products p
WHERE (@categoryId IS NULL OR p.CategoryId = @categoryId)
  AND (@audienceId IS NULL OR p.AudienceId = @audienceId)
  AND (@maxPrice   IS NULL OR p.Price <= @maxPrice)          -- see 4.4 price note
  AND (@minPriceEx IS NULL OR p.Price >  @minPriceEx)
  AND EXISTS (SELECT 1 FROM ProductVariants v
              WHERE v.ProductId = p.Id AND v.Stock > 0
                AND (@sizeIds IS NULL OR v.SizeId IN (@sizeIds))
                AND (@colorId IS NULL OR v.ColorId = @colorId)
                AND (@excludeColorId IS NULL OR v.ColorId <> @excludeColorId))
ORDER BY                                                     -- with @queryVector (D-114):
  p.Embedding IS NULL,                                       --   products without embedding last
  p.Embedding <=> @queryVector                               --   pgvector cosine distance
                                                             -- without @queryVector: p.Price, p.Id
LIMIT @limit
```
  - הכול ב-LINQ, כולל הדירוג הווקטורי: `EF.Property<Vector>(p, nameof(Product.Embedding)).CosineDistance(...)`. בלי SQL גולמי (D-114).
  - השאילתה טוענת גם את הווריאנטים (עם המידה והצבע), כדי ש-Services יחשב `availableSizes` ו-`availableColors` בלי שאילתה נוספת.
- **`ChatHistoryRepository`**, ‏**`SettingsRepository`**, ‏**`DatabaseHealth`** (`Database.CanConnectAsync()`, ‏D-75).

**`Clients/`** (typed `HttpClient`, ‏D-77)
- **`CohereEmbeddingService : IEmbeddingService`** (D-08, ‏D-113): כל קריאה נרשמת בלוג (מספר הטקסטים, המודל, משך הזמן), בלי המפתח.
- **`AiServiceClient : IAiServiceClient`** (D-19, ‏D-34): ‏`POST /chat` עם `X-Internal-Key` ו-`X-Request-Id`. רשת, timeout או 5xx זורקים `AiServiceUnavailableException`. הגוף נרשם בלוג.

**`Extensions/DependencyInjection.AddInfrastructure(configuration)`:** ‏`AddDbContext` (עם `EnableSensitiveDataLogging`, ‏D-71), ה-Repositories, ‏`DatabaseHealth`, ‏`AddHttpClient` לשני הלקוחות, וה-Options שלהם.

### 4.7 ‏Shop.Api (D-19, ‏D-29, ‏D-73, ‏D-75, ‏D-76)

**Controllers** (דקים: מקבלים, קוראים לשירות אחד, מחזירים)

| Controller | נתיב | קורא ל- |
|------------|------|---------|
| `ChatController` | `POST /api/chat` (עם הגבלת קצב) | `ChatService.HandleAsync(request, HttpContext.TraceIdentifier)` |
| `ProductsController` | `GET /api/products` | `ProductCardBuilder.BuildCatalogAsync()` |
| `ToolsController` | `GET /tools/schema`, ‏`GET /tools/facets`, ‏`POST /tools/{name}` | `ToolRegistry`, ‏`FacetsService`. שם לא מוכר מחזיר 404 |
| `HealthController` | `GET /health` | `IDatabaseHealth.CanConnectAsync()`: ‏200 `{status: "ok"}` או 503 |

**`Middleware/`**
- **`RequestIdMiddleware`** (D-47): קורא את `X-Request-Id`. אם הוא חסר, יוצר מזהה חדש ורושם אזהרה, כמו ב-ai-service (D-53). שם אותו ב-`HttpContext.TraceIdentifier`, מחזיר אותו בכותרת התשובה, ופותח scope של לוג, כך שהמזהה מופיע בכל שורת לוג של הבקשה.
- **`InternalKeyMiddleware`** (D-19): רק לנתיבים שמתחילים ב-`/tools`. בודק את `X-Internal-Key` מול `INTERNAL_API_KEY` בהשוואה בזמן קבוע (`CryptographicOperations.FixedTimeEquals`). אם לא תואם, 401.

**`Handlers/GlobalExceptionHandler`** (D-73): ממפה חריגות ל-`ProblemDetails`, עם שדות החוזה ברמה העליונה:

| חריגה | סטטוס | שדות |
|-------|--------|------|
| `ToolValidationException` | 400 | `error`, ‏`field`, ‏`message`, ‏`allowed` |
| `ChatValidationException` | 400 | `error`, ‏`message` |
| `AiServiceUnavailableException` | 503 | `error: AI_UNAVAILABLE`, ‏`message` |
| כל השאר | 500 | בלי פרטים פנימיים. נרשם בלוג |

**`Program.cs`:** רק חיווט, לפי הסדר:
1. **רישום:** `AddInfrastructure`, השירותים וה-Tools (D-77), ‏Options, ‏`AddExceptionHandler`, ‏`AddProblemDetails`, ‏`AddHttpLogging` (עם גופים), ‏`AddJsonConsole`, ‏CORS, ‏rate limiter, ‏Controllers.
2. **הרצת `SeedDataLoader`** בתוך `CreateScope()`.
3. **צינור הבקשה:** Forwarded Headers, ‏`RequestIdMiddleware`, ‏HttpLogging, ‏`UseExceptionHandler`, ‏CORS, ‏rate limiter, ‏`InternalKeyMiddleware`, ‏`MapControllers`.

### 4.8 רישום ב-DI ומשך החיים (D-77)
הטבלה המלאה ב-D-77. בקיצור:
- **Scoped:** כל מה שתלוי במסד: `AppDbContext`, ה-Repositories, שירותי הלוגיקה, ה-Tools ו-`ToolRegistry`.
- **Singleton:** מה שבלי מצב: `PriceCalculator`, ‏`ImageSelector`, ה-Options וה-middleware.
- **Transient דרך `AddHttpClient`:** ‏`CohereEmbeddingService` ו-`AiServiceClient`.
- **Tool חדש:** מחלקה ב-`Shop.Services/Tools/`, ושורה אחת ב-`AddInfrastructure()` (D-147): `services.AddScoped<ITool, NewTool>();`.

### 4.9 לוגים ב-server (D-43, ‏D-47, ‏D-71)
- **מזהה בקשה:** ‏`RequestIdMiddleware` (סעיף 4.7). ‏`ChatService` מעביר אותו ל-`AiServiceClient`, שמעביר אותו ל-ai-service ב-`POST /chat`. בקריאות ל-`/tools/*`, ‏ai-service שולח את אותו מזהה.
- **איך, בלי חבילות חדשות:**
  - **פורמט:** `AddJsonConsole` עם scopes. ‏JSON ל-stdout. מקומית בטרמינל של docker compose, ובענן ב-Cloud Logging.
  - **בקשות ותשובות:** `HttpLogging`, כולל הגוף, הסטטוס ומשך הזמן.
  - **השאילתות שהורצו:** הלוג של EF Core, עם `EnableSensitiveDataLogging` לערכי הפרמטרים.
  - **החלופות ולמה:** שורת לוג מפורשת ב-`AlternativesFinder`.
  - **הקריאות ל-Cohere ול-ai-service:** שורות לוג מפורשות בלקוחות.
- **סודות:** ‏`HttpLogging` מסתיר כל כותרת שלא הותרה במפורש, ולכן `X-Internal-Key` מוסתר אוטומטית. מפתח Cohere לא נרשם אף פעם. כל השאר, כולל תוכן השיחות, נשמר במלואו (D-43).
- הלוגים ב-ai-service: סעיף 5.8. ב-client: ‏`ChatApi` יוצר את המזהה (סעיף 6).

### 4.10 בדיקות ב-server (D-78)
- **`Shop.Services.Tests`** (רצות כברירת מחדל): fakes כתובים ביד ל-Repositories, ל-`IEmbeddingService` ול-`IAiServiceClient`.
  - ‏`AlternativesFinder`: כל `reason`, כיבוד `strict`, ‏`PerType`, קטגוריה וקהל לא מורפים, ושה-`ProductQuery` שנבנה נכון.
  - ‏`ProductSearchService`, ‏`CatalogValueResolver` (ערך לא מוכר מחזיר `allowed`), שני ה-Tools, ‏`ToolRegistry`.
  - **בדיקת סנכרון הסכמות (D-12):** לכל `ITool`, שמות המאפיינים ב-`InputType` (ב-camelCase) שווים למפתחות ב-`InputSchema.properties`.
  - ‏`ChatService` (שמירה גם כש-`outcome` אינו `ok`, ‏503, ולידציה), ‏`ProductCardBuilder`, ‏`PriceCalculator`, ‏`ImageSelector`.
- **`Shop.Infrastructure.Tests`** (`[Trait("Category", "Integration")]`, לא רצות כברירת מחדל): ‏`CatalogRepository.SearchAsync` מול SQL Server בקונטיינר: כל מסנן, הסתרת וריאנט עם מלאי 0, ‏`SizeIds`, ‏`ExcludeColorId`, ‏`MinPriceExclusive`, ודירוג וקטורי. **המסד: Postgres של docker compose, במסד נפרד `shop_test` (D-99).**
- **הרצה:** `dotnet test server/ --filter "Category!=Integration"`. האינטגרציה: `dotnet test server/ --filter "Category=Integration"`, כשהמסד של docker compose רץ.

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
החלק הקבוע מגיע ראשון, והרשימות בסוף (D-09).
**הנוסח העדכני נמצא ב-`ai-service/app/prompt_builder.py`.** הוא כויל מול סט ההערכה בכרטיס 2.5, והכללים שנוספו מתועדים ב-D-137. למטה נשמרה הטיוטה הראשונה, לתיעוד:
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
    def __init__(self, settings: Settings): ...   # AsyncAnthropic(timeout=LLM_TIMEOUT_SECONDS, max_retries=LLM_MAX_RETRIES)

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
- **עיצוב (D-145):** צבעים מהלוגו של אלעד מערכות כמשתני CSS ב-`styles.css` (טורקיז ראשי, מג'נטה ל"אזל מהמלאי"), גופני מערכת, ו-`favicon.svg`. בטלפון (עד 600px) הקטלוג בשתי עמודות. הצ'אט מתחיל סגור, ונפתח כחלון עם שוליים ורקע מטושטש שלחיצה עליו סוגרת (D-146).
- **`App`:** מעטפת בלבד: כותרת, ‏`CatalogPage` ו-`ChatPanel`.
- **`CatalogPage`:** ב-`ngOnInit` קורא ל-`CatalogApi.getProducts()`, ומציג רשת של `ProductCard`. מצבי טעינה ושגיאה מוצגים כטקסט, ובטעינה גם עיגול מסתובב.
- **`ChatPanel`:** חלון בצד שמאל של המסך (`position: fixed`), שנפתח ונסגר עם `toggle()`. ‏`send(text)`:
  1. מוסיף את הודעת המשתמש לרשימה.
  2. ‏`isWaiting.set(true)`.
  3. קורא ל-`ChatApi.send(sessionId, text)`.
  4. בהצלחה, מוסיף את הודעת העוזר עם `products`. בשגיאה, מוסיף הודעת מערכת עם `errorMessageFor(error)`.
  5. ‏`isWaiting.set(false)`.
  - כפתור השליחה מושבת בזמן ההמתנה ובהודעה ריקה.
  - שדה הקלט מוגבל ל-500 תווים, עם מונה.
  - ‏`sessionId`: ‏`crypto.randomUUID()`, נשמר ב-`sessionStorage` יחד עם ההודעות שעל המסך (D-141).
  - כשהשיחה ריקה מוצגות 4 שאלות לדוגמה (`EXAMPLE_QUESTIONS`), כל אחת עם תווית של סוג הבקשה שהיא מדגימה. לחיצה שולחת אותה (D-145).
  - אחרי כל הודעה, ובתחילת ההמתנה, גוללים לתחילת ההודעה האחרונה (`afterRenderEffect`, ‏D-145).
- **`ChatApi.send(sessionId, message)`:** ‏`POST {apiBaseUrl}/api/chat`, עם `X-Request-Id` חדש לכל שליחה (D-47). ‏`apiBaseUrl` מגיע מ-`src/environments/environment.ts` (D-106).
- **`CatalogApi.getProducts()`:** ‏`GET {apiBaseUrl}/api/products` (D-76).
- **`errorMessageFor(error)`:** אם השרת החזיר `message` (‏400, ‏429, ‏503) מציגים אותו (D-34). אחרת, הודעה כללית (D-111).
- **`WaitingIndicator`:** עיגול מסתובב בבועה של העוזר, וטקסטים לפי זמן, בניסוח שתמיד נכון (D-16), לפי ARCHITECTURE §6.
- **`ProductCard`:** תמונה ביחס 3:4, שם, מחיר עם "₪", מידות זמינות וצבעים זמינים. מוצר בלי מידות במלאי מקבל תווית "אזל מהמלאי" על תמונה דהויה. אותו רכיב בקטלוג ובצ'אט. ‏**כל התוכן מוצג כטקסט, בלי `innerHTML`.**
- **`MessageBubble`:** טקסט, ואחריו כרטיסים. ההודעות של המשתמש מיושרות לצד אחד, ושל העוזר לצד השני.
  - **Markdown (D-144):** ‏`formatText(text)` מפרק את הטקסט לבלוקים (פסקה או רשימה), לשורות ולקטעים (רגיל או מודגש). התבנית בונה `<p>`, ‏`<ul>` ו-`<strong>`, וכל קטע מוצג עם `{{ }}`, בלי `innerHTML`. נתמכים רק `**מודגש**` ושורות שמתחילות ב-`- `.

---

## 7. הודעות קבועות *(P-16, הנוסח טעון אישור)*

| מפתח | איפה | נוסח (טיוטה) |
|------|------|---------------|
| `TOOL_FAILURE` | Python, ‏`outcome=tool_failure` | "לא הצלחתי לבדוק את המלאי כרגע, נסו שוב מאוחר יותר." (אושר, D-126) |
| `LIMIT_REACHED` | Python, ‏`outcome=limit_reached` | "לא הצלחתי להשלים את הבדיקה. אפשר לנסח את הבקשה בצורה פשוטה יותר?" |
| `LLM_INCOMPLETE` | Python, ‏`outcome=llm_incomplete` (D-55) | "לא הצלחתי להשלים את התשובה. נסו לנסח את השאלה שוב." (אושר, D-126) |
| `RATE_LIMITED` | ‏.NET, 429 | "נשלחו הרבה הודעות בזמן קצר. נסו שוב בעוד דקה." (אושר, D-140) |
| `MESSAGE_TOO_LONG` | ‏.NET, 400 | "ההודעה ארוכה מדי (עד 500 תווים)." (אושר, D-140) |
| `AI_UNAVAILABLE` | ‏.NET, 503 | "העוזר לא זמין כרגע. נסו שוב בעוד רגע." |

---

## 8. משתני סביבה

| שירות | משתנה | ברירת מחדל | מקור |
|-------|-------|-------------|------|
| .NET | `ConnectionStrings__Default` | — | Secret Manager, ‏P-22 |
| .NET | `AiService__BaseUrl` | — | ב-compose: `http://ai-service:8000` |
| .NET | `AiService__TimeoutSeconds` | `60` | D-108 |
| .NET | `INTERNAL_API_KEY` | — | Secret Manager, ‏D-19. מקומית: user-secrets (D-95). חסר: השרת לא עולה |
| .NET | `Cohere__ApiKey` | — | Secret Manager |
| .NET | `Cohere__Model` | `embed-v4.0` (D-113) | |
| .NET | `Cors__AllowedOrigin` | — | D-106. מקומית: `http://localhost:4200` |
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
| Python | `LLM_TIMEOUT_SECONDS` | `20` | D-56, ‏D-127 |
| Python | `LLM_MAX_RETRIES` | `1` | D-127 |
| Python | `LLM_INPUT_PRICE_PER_MTOK` | `0.10` | D-56 |
| Python | `LLM_OUTPUT_PRICE_PER_MTOK` | `0.50` | D-56 |
| Python | `LOG_LEVEL` | `INFO` | D-53 |
| Angular | `apiBaseUrl` (`src/environments/environment.ts`) | `http://localhost:5255` | D-106 |

ההגדרות העסקיות (אחוז המחיר, צעד המידה ומספר החלופות לכל סוג) **אינן** משתני סביבה. הן יושבות ב-`StoreSettings` במסד (D-11, ‏D-14).

---

## 9. הרצה מקומית (D-03, ‏P-01)
- ‏`cp .env.example .env`, ממלאים מפתחות, ואז `docker compose up --build`.
- **server מחוץ ל-compose** (Visual Studio, ‏`dotnet ef`): מחרוזת החיבור ב-`dotnet user-secrets` של `Shop.Api`, תחת `ConnectionStrings:Default` (D-90). גם `INTERNAL_API_KEY` שם, עם אותו ערך כמו ב-`.env` (D-95).
- ‏`sqlserver`: האימג' `mcr.microsoft.com/mssql/server:2025-latest`, ‏`MSSQL_PID=Express`, ‏`ACCEPT_EULA=Y`, עם healthcheck. השירות `backend` מחכה שהמסד יהיה תקין.
- **מאחורי נטפרי** (במחשב של המשתמש): ייתכן שיידרשו תעודות בבניית האימג'ים ובקריאות היוצאות. ב-Python משתמשים ב-truststore. אם יידרש משהו בבנייה, נפתור כשנגיע לזה, בלי לכבות בדיקת תעודות.

## 10. פריסה ל-GCP (D-03, ‏D-19, ‏D-20, ‏D-132 עד D-135)
- Cloud SQL for PostgreSQL 16 עם pgvector (D-99), ב-`us-east1`. ה-server מתחבר דרך החיבור המובנה של Cloud Run ל-Cloud SQL (socket ב-`/cloudsql/...`).
- שלושה שירותי Cloud Run ב-`us-east1`: ‏`server` (פורט 8080, עד 2 מופעים), ‏`ai-service` (פורט 8000, מופע אחד), ‏`client` (פורט 80, מופע אחד). מינימום 0 בכולם (D-134).
- הסודות מגיעים מ-Secret Manager כמשתני סביבה.
- תקרת הוצאה של 4 דולר בקונסולה של Anthropic, והתראות תקציב ב-GCP ב-50% וב-90%.
- פריסה רציפה מ-GitHub: כל push לענף `deployment` מפעיל את הטריגרים ב-Cloud Build, שמריצים את `cloudbuild.yaml` (build עם BuildKit, ‏push ו-deploy). כל טריגר בונה רק את התיקייה שלו. הכתובות קבועות, ולא מוחקים או משנים שם לשירות (D-133, ‏D-135).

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

**התוכן עצמו נקבע ב-D-81.** הקובץ נמצא ב-`server/Shop.Infrastructure/Data/SeedData.json`, והגרסה הקריאה שלו ב-[CATALOG.md](CATALOG.md). התוכן כולל את מקרי הקצה:
- פריט שאזל במידה מסוימת וזמין במידה סמוכה.
- פריט שמחירו כ-10% מעל תקרה נפוצה.
- קטגוריה עם קהל יחיד.

## 12. נקודות הרחבה (הכנה ל"פיצ'ר בזמן אמת" בראיון)

| פיצ'ר אפשרי | מה משנים |
|--------------|----------|
| ‏`check_availability` (D-10) | מחלקה חדשה ב-`Shop.Services/Tools/` שמממשת `ITool`, ושורת רישום ב-`AddInfrastructure()` (D-147). אפשר לשקול שורה בפרומפט. ‏Python לא משתנה |
| מבצעים (D-06) | שדה ב-`Product` ומיגרציה עם `SalePrice NULL`, ‏`PriceCalculator`, תנאי המחיר ב-`CatalogRepository` (4.4, ‏D-74), שדה בפלט ה-Tool, ושורה בפרומפט |
| ‏RAG על מידע החנות (D-08) | טבלת קטעים עם VECTOR, טעינה דרך `IEmbeddingService`, ו-Tool בשם `search_store_info` (מחלקה אחת) |
| שינוי אחוז החלופות (D-11) | ‏`UPDATE StoreSettings`, בלי פריסה |
| החלפת מודל (D-02) | משתנה הסביבה `LLM_MODEL` |

## 13. הגדרת "סיום" לכל משימה
- הקוד עובר build ובדיקות.
- כל קובץ חדש כולל הערות בעברית במקומות שלא מובנים מאליהם.
- כל סטייה מה-SPEC נרשמת: החלטה חדשה נכנסת ל-DECISIONS (אחרי אישור), והצעה נכנסת ל-OPEN_ITEMS.
- אם נוסף פריט ל"מה לא הספקתי" או ל"מה הייתי משפר", הוא נרשם ב-DECISIONS תחת "שיפור עתידי".
