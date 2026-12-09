# כרטיס 1.4: תשתית ה-Tools, אילו מחלקות ומי קורא למי

> מסמך עבודה לכרטיס 1.4. המקורות: SPEC §4.3, ‏§4.4 ו-§4.7, ‏ARCHITECTURE §4.1 ו-§4.2, ו-API.md §3.
> המסמך מתמקד רק במה שקשור ל-Tools. הוא לא משנה החלטות, אלא מסביר אותן. שתי שאלות פתוחות מסומנות בסעיף 6.

## 1. למה התרשים ב-ARCHITECTURE §4.2 נראה שונה מהכרטיס

לתרשים המחלקות של Services ולרשימה בכרטיס יש מטרות שונות:

- **התרשים מציג את המצב הסופי של כל הפרויקט**, ולא רק של כרטיס 1.4. לכן יש בו גם מחלקות של הצ'אט, של החיפוש ושל החלופות, שייבנו בכרטיסים הבאים.
- **התרשים מציג רק מחלקות שיש להן התנהגות.** ‏DTOs וחריגות לא מצוירים בו, כי אין בהם לוגיקה. הם מופיעים רק בעץ התיקיות ב-SPEC §3. לכן `ToolSchemaDto`, ‏`FacetsDto`, ‏`CatalogLookups` ו-`ToolValidationException` לא מופיעים בתרשים, אבל הם כן חלק מהכרטיס.

### 1.1 מה מהתרשים נבנה עכשיו, ומה לא

| מחלקה בתרשים | בכרטיס 1.4? | מתי |
|--------------|-------------|-----|
| `ITool` | כן | |
| `ToolRegistry` | כן | |
| `FacetsService` | כן | |
| `CatalogValueResolver` | כן (בונים ובודקים. עוד אין מי שקורא לו בקוד הייצור) | |
| `ICatalogRepository` | חלקית: רק `GetLookupsAsync` | שאר המתודות ב-1.5 ואילך |
| `SearchProductsTool`, ‏`GetProductDetailsTool` | לא | 1.5 |
| `ProductSearchService`, ‏`IPriceCalculator` / `PriceCalculator` | לא | 1.5 |
| `AlternativesFinder`, ‏`SettingsService`, ‏`ISettingsRepository` | לא | 1.6 |
| `IEmbeddingService` | לא | 2.1 (חיפוש לפי `text`) |
| `ChatService`, ‏`ProductCardBuilder`, ‏`ImageSelector`, ‏`IChatHistoryRepository`, ‏`IAiServiceClient`, ‏`IDatabaseHealth` | לא, ולא קשורים ל-Tools | כרטיסי הצ'אט, הקטלוג וה-health |

### 1.2 מה נבנה עכשיו ולא מופיע בתרשים

| מחלקה | סוג | למה לא בתרשים |
|-------|-----|----------------|
| `ToolSchemaDto` | DTO | DTOs לא מצוירים |
| `FacetsDto` | DTO | DTOs לא מצוירים |
| `CatalogLookups` | DTO | DTOs לא מצוירים |
| `ToolValidationException` | חריגה | חריגות לא מצוירות. מוזכרת בהערות לתרשים |
| `ToolsController`, ‏`InternalKeyMiddleware`, ‏`RequestIdMiddleware`, ‏`GlobalExceptionHandler` | Shop.Api | מופיעות בתרשים אחר: ARCHITECTURE §4.1 |
| `CatalogRepository` | Shop.Infrastructure | מופיעה בתרשים אחר: ARCHITECTURE §4.3 |
| `FakeTool`, ‏`FakeCatalogRepository` | פרויקט הבדיקות בלבד | לא קוד ייצור |

## 2. כל מחלקה: האם היא מממשת ממשק, ומי קורא לה

| מחלקה | פרויקט / תיקייה | מממשת | מי קורא לה | מי יוצר אותה (DI) |
|-------|-----------------|-------|-------------|---------------------|
| `ITool` | Services/Interfaces | (היא הממשק) | `ToolRegistry` | — |
| `ToolRegistry` | Services/Classes | שום ממשק (D-72) | `ToolsController` | Scoped, ב-`Program.cs` |
| `FacetsService` | Services/Classes | שום ממשק | `ToolsController` | Scoped, ב-`Program.cs` |
| `CatalogValueResolver` | Services/Classes | שום ממשק | ב-1.4: רק הבדיקות (ואולי `FacetsService`, ראו שאלה 1). מ-1.5: ‏`ProductSearchService` ו-`AlternativesFinder` | Scoped, ב-`Program.cs` |
| `ICatalogRepository` | Services/Interfaces | (היא הממשק) | `FacetsService` או `CatalogValueResolver` | — |
| `CatalogRepository` | Infrastructure/Repositories | `ICatalogRepository` | דרך הממשק בלבד | Scoped, ב-`AddInfrastructure` |
| `CatalogLookups` | Services/DTOs | record | מוחזר מ-`GetLookupsAsync` | — |
| `FacetsDto` | Services/DTOs | record | מוחזר מ-`FacetsService.GetAsync` | — |
| `ToolSchemaDto` | Services/DTOs | record | מוחזר מ-`ToolRegistry.GetSchemas` | — |
| `ToolValidationException` | Services/Exceptions | יורשת מ-`Exception` | נזרקת מ-`CatalogValueResolver` ומ-`ToolRegistry`. נתפסת ב-`GlobalExceptionHandler` | — |
| `ToolsController` | Api/Controllers | יורשת מ-`ControllerBase` | ASP.NET, לפי הנתיב | ASP.NET, לכל בקשה |
| `RequestIdMiddleware` | Api/Middleware | שום ממשק (middleware רגיל עם `InvokeAsync`) | צינור הבקשה, לכל בקשה | נוצרת פעם אחת (`UseMiddleware`) |
| `InternalKeyMiddleware` | Api/Middleware | שום ממשק | צינור הבקשה, לכל בקשה. פועלת רק על `/tools` | נוצרת פעם אחת (`UseMiddleware`) |
| `GlobalExceptionHandler` | Api/Handlers | `IExceptionHandler` (ממשק מובנה של ASP.NET) | `UseExceptionHandler`, כשנזרקת חריגה | Singleton (`AddExceptionHandler`) |

## 3. הנתיבים

| שיטה | URL | מתודה ב-Controller | קוראת ל- |
|------|-----|---------------------|----------|
| GET | `/tools/schema` | `ToolsController.GetSchema()` | `ToolRegistry.GetSchemas()` |
| GET | `/tools/facets` | `ToolsController.GetFacetsAsync(ct)` | `FacetsService.GetAsync(ct)` |
| POST | `/tools/{name}` | `ToolsController.ExecuteAsync(name, input, ct)` | `ToolRegistry.Exists(name)`, ואז `ToolRegistry.ExecuteAsync(name, input, ct)` |

ה-Controller מוגדר עם `[Route("tools")]`, בלי הקידומת `api` (D-33).

## 4. תרשימי זרימה

### 4.1 הדרך של כל בקשה ל-`/tools/*` בצינור

ה-middleware רצים לפי הסדר שבו הם נרשמו ב-`Program.cs` (SPEC §4.7). כל אחד מהם יכול לעצור את הבקשה, או להעביר אותה הלאה עם `await _next(context)`.

```mermaid
flowchart TD
    A["ai-service: HTTP request to /tools/..."] --> B["RequestIdMiddleware.InvokeAsync"]
    B --> B1{"X-Request-Id header present?"}
    B1 -- no --> B2["create new id + log warning"]
    B1 -- yes --> B3["use it"]
    B2 --> B4["HttpContext.TraceIdentifier = id<br/>add id to response header<br/>open log scope"]
    B3 --> B4
    B4 --> C["HttpLogging: logs request + body"]
    C --> D["UseExceptionHandler: wraps everything below"]
    D --> E["InternalKeyMiddleware.InvokeAsync"]
    E --> E1{"path starts with /tools ?"}
    E1 -- no --> G["MapControllers"]
    E1 -- yes --> E2{"FixedTimeEquals(X-Internal-Key, INTERNAL_API_KEY)"}
    E2 -- no --> E3["401, request stops here"]
    E2 -- yes --> G
    G --> H["ToolsController: GetSchema / GetFacetsAsync / ExecuteAsync"]
```

### 4.2 `GET /tools/schema`

```mermaid
flowchart TD
    A["ToolsController.GetSchema()"] --> B["ToolRegistry.GetSchemas()"]
    B --> C["foreach ITool tool in _tools<br/>(IEnumerable of ITool, injected by DI)"]
    C --> D["new ToolSchemaDto(tool.Name, tool.Description, tool.InputSchema)"]
    D --> E["List of ToolSchemaDto"]
    E --> F["Ok( { tools: [...] } )"]
    F --> G["200 JSON: name, description, input_schema"]
```

- בסוף 1.4 אין אף Tool רשום, ולכן הרשימה ריקה: `{"tools": []}`. שני ה-Tools יופיעו בה בכרטיס 1.5.
- השדה של הסכמה חייב להיקרא `input_schema`, כמו ב-Anthropic Messages API. ‏ASP.NET כותב JSON ב-camelCase כברירת מחדל (`inputSchema`), ולכן על המאפיין ב-`ToolSchemaDto` צריך לשים `[JsonPropertyName("input_schema")]`.

### 4.3 `GET /tools/facets`

```mermaid
flowchart TD
    A["ToolsController.GetFacetsAsync(ct)"] --> B["FacetsService.GetAsync(ct)"]
    B --> C["get CatalogLookups<br/>(directly from ICatalogRepository, or via CatalogValueResolver: open question 1)"]
    C --> D["ICatalogRepository.GetLookupsAsync(ct)"]
    D --> E["CatalogRepository.GetLookupsAsync(ct)"]
    E --> F[("4 queries via AppDbContext:<br/>Categories, Audiences, Colors, Sizes")]
    F --> G["new CatalogLookups(categories, audiences, colors, sizes)"]
    G --> H["FacetsService builds 4 lists of names:<br/>sizes ordered by SortOrder<br/>others ordered by Name"]
    H --> I["new FacetsDto(categories, audiences, colors, sizes)"]
    I --> J["200 JSON"]
```

- ‏`CatalogRepository` לא ממיין. המיון נעשה ב-`FacetsService`, וכך אפשר לבדוק אותו בבדיקת יחידה בלי מסד (פריט הבדיקה "FacetsService: מידות לפי SortOrder").

### 4.4 `POST /tools/{name}`

```mermaid
flowchart TD
    A["ToolsController.ExecuteAsync(name, JsonElement input, ct)"] --> B{"ToolRegistry.Exists(name)"}
    B -- no --> C["return NotFound() : 404"]
    B -- yes --> D["ToolRegistry.ExecuteAsync(name, input, ct)"]
    D --> E["find the ITool whose Name == name"]
    E --> F["try: tool.ExecuteAsync(input, ct)"]
    F --> G{"what happened?"}
    G -- "result object" --> H["Ok(result) : 200"]
    G -- "JsonException (bad input shape)" --> I["throw ToolValidationException(INVALID_VALUE, ...)"]
    G -- "ToolValidationException" --> J["passes up as is"]
    G -- "any other exception" --> K["passes up as is"]
    I --> L["GlobalExceptionHandler (4.5)"]
    J --> L
    K --> L
```

- בכרטיס 1.4 הזרימה הזו רצה רק עם `FakeTool` שבבדיקות. ב-1.5 יירשמו `SearchProductsTool` ו-`GetProductDetailsTool`, בלי שינוי ב-`ToolRegistry` או ב-Controller.
- ‏`JsonException` נזרקת כשה-Tool מפענח את `input` למחלקת הקלט שלו (למשל `"limit": "abc"`). ה-Registry מתרגם אותה לשגיאה שהמודל יכול לתקן.

### 4.5 שגיאה: `GlobalExceptionHandler.TryHandleAsync`

```mermaid
flowchart TD
    A["exception thrown anywhere below UseExceptionHandler"] --> B["GlobalExceptionHandler.TryHandleAsync(context, exception, ct)"]
    B --> C{"exception type"}
    C -- ToolValidationException --> D["400 ProblemDetails<br/>+ error, field, message, allowed at top level"]
    C -- "anything else" --> E["log the exception<br/>500 ProblemDetails, no internal details"]
    D --> F["ai-service: tool_result is_error=true to the model"]
    E --> G["ai-service: system failure, fixed message, model not called again"]
```

- ‏`ChatValidationException` ו-`AiServiceUnavailableException` יתווספו לכאן בכרטיסי הצ'אט. בכרטיס 1.4 יש רק `ToolValidationException` וכל השאר.

### 4.6 ‏`CatalogValueResolver.ResolveColorIdAsync("לבן")`

אותה זרימה בדיוק חלה על `ResolveCategoryIdAsync`, ‏`ResolveAudienceIdAsync` ו-`ResolveSizeAsync` (שמחזירה את כל ה-`Size`, כולל `SortOrder`).

```mermaid
flowchart TD
    A["ResolveColorIdAsync(name, ct)"] --> B{"_lookups already loaded in this request?"}
    B -- no --> C["_lookups = await ICatalogRepository.GetLookupsAsync(ct)"]
    B -- yes --> D["use _lookups"]
    C --> D
    D --> E["find color where Name == name (exact match)"]
    E --> F{"found?"}
    F -- yes --> G["return color.Id"]
    F -- no --> H["throw ToolValidationException(<br/>error: INVALID_VALUE, field: color,<br/>allowed: all color names)"]
```

- המחלקה רשומה כ-Scoped, ולכן נוצר מופע חדש לכל בקשה. השדה `_lookups` נשמר רק עד סוף הבקשה, וכך ב-1.5 שלוש קריאות resolve באותו חיפוש יוצרות שאילתה אחת בלבד.

### 4.7 בדיקת הסנכרון בין הסכמה למחלקת הקלט (D-12)

```mermaid
flowchart TD
    A["test: foreach ITool tool in [FakeTool]<br/>(from 1.5: the real tools too)"] --> B["names in code:<br/>tool.InputType.GetProperties()<br/>converted to camelCase"]
    A --> C["names in schema:<br/>serialize tool.InputSchema to JSON<br/>read the keys of 'properties'"]
    B --> D{"same set of names?"}
    C --> D
    D -- yes --> E["test passes"]
    D -- no --> F["test fails, message lists the missing names on each side"]
```

- ‏`GetProperties()` הוא reflection, וזה השימוש היחיד בו. הוא נמצא רק בבדיקה, לא בקוד הייצור.
- כדי לוודא שהבדיקה באמת נכשלת כשמוסיפים שדה רק בצד אחד (פריט 4 בצ'קליסט), יש בדיקה שנייה עם `BrokenFakeTool` מכוון. היא בודקת שההשוואה מחזירה הבדל.

## 5. רישום ב-DI (D-77)

```csharp
// Program.cs
builder.Services.AddInfrastructure(builder.Configuration);   // includes ICatalogRepository -> CatalogRepository (Scoped)
builder.Services.AddScoped<CatalogValueResolver>();
builder.Services.AddScoped<FacetsService>();
builder.Services.AddScoped<ToolRegistry>();
// from card 1.5: builder.Services.AddScoped<ITool, SearchProductsTool>(); ...
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
```

ה-middleware לא נרשמים כאן. הם מתווספים לצינור עם `app.UseMiddleware<...>()`, לפי הסדר שבתרשים 4.1.

## 6. שאלות פתוחות לפני הקוד

1. **מאיפה `FacetsService` מקבל את טבלאות העזר?** בתרשים ב-ARCHITECTURE §4.2 יש חץ `FacetsService --> CatalogValueResolver`, אבל ל-resolver אין מתודה שמחזירה את כל הטבלאות, אלא רק `Resolve...` לפי שם.
   - **אפשרות א' (מומלצת): ‏`FacetsService` מקבל את `ICatalogRepository` ישירות.** זה פשוט יותר: בבקשת facets אין קריאת resolve, ולכן אין תועלת במטמון של ה-resolver. מחייב תיקון של החץ בתרשים.
   - **אפשרות ב': להוסיף ל-resolver מתודה ציבורית `GetLookupsAsync()`**, ו-`FacetsService` ישתמש בה. התרשים נשאר כמו שהוא, אבל ל-resolver נוסף תפקיד שני.
2. **צורת התשובה של `/tools/schema`:** ‏`{ "tools": [...] }`. בתרשים ב-ARCHITECTURE §4.1 מופיע טיפוס בשם `ToolSchemas` שלא הוגדר בשום מקום.
   - **ההמלצה:** ה-Controller מחזיר `Ok(new { tools = registry.GetSchemas() })`, בלי מחלקה נוספת.
