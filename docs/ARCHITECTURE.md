# ארכיטקטורה ושרטוטים

> **מעמד:** חלוקת האחריות בין הרכיבים והזרימות נגזרות מהחלטות (D-xx מצוינות ליד כל שרטוט).
> **שמות המחלקות, הקבצים והשיטות הם הצעה** (P-04 ל-.NET). ב-ai-service הם אושרו (D-50), וב-client אושרו (D-64). מותר לשנות אותם, ובתנאי שמעדכנים את הקובץ הזה ואת SPEC.md.
> התוויות בשרטוטים באנגלית, כדי שהשרטוטים לא יתבלגנו בכיוון מימין לשמאל.

## תוכן
1. [שרטוט רכיבים](#1-שרטוט-רכיבים)
2. [פריסה ב-GCP](#2-פריסה-ב-gcp)
3. [מודל נתונים (ER)](#3-מודל-נתונים-er)
4. [מחלקות .NET](#4-מחלקות-net)
5. [מחלקות Python](#5-מחלקות-python)
6. [רכיבי Angular](#6-רכיבי-angular)
7. [תרשימי רצף לפי סוג בקשה](#7-תרשימי-רצף-לפי-סוג-בקשה)
8. [אלגוריתם החלופות](#8-אלגוריתם-החלופות)
9. [לולאת ה-Tools ב-Python](#9-לולאת-ה-tools-ב-python)
10. [RAG: מתי כן ומתי לא (לתרשים ב-README)](#10-rag-מתי-כן-ומתי-לא)

---

## 1. שרטוט רכיבים
*(D-01, ‏D-02, ‏D-08, ‏D-09, ‏D-19)*

```mermaid
flowchart LR
    subgraph Browser
        NG["Angular SPA, RTL<br/>catalog page +<br/>chat panel (left)"]
    end

    subgraph DotNet[".NET API (public)"]
        CHAT["/api/chat<br/>validation, rate limit,<br/>history, product cards"]
        PRODUCTS["/api/products<br/>catalog cards (P)"]
        TOOLS["/tools/*<br/>schema, facets,<br/>search_products, get_product_details"]
        KEYMW["InternalKeyMiddleware"]
    end

    subgraph Py["Python AI service"]
        LOOP["/chat<br/>prompt + tool loop<br/>+ marker validation"]
        GW["LlmGateway"]
    end

    DB[("SQL Server 2025<br/>catalog, settings,<br/>chat history, vectors")]
    CLAUDE["Anthropic API<br/>Claude Haiku 5.5"]
    COHERE["Cohere API<br/>embeddings"]

    NG -- "POST /api/chat + X-Request-Id" --> CHAT
    NG -- "GET /api/products" --> PRODUCTS
    PRODUCTS --> DB
    CHAT -- "POST /chat + X-Internal-Key + X-Request-Id" --> LOOP
    LOOP -- "GET schema / facets<br/>POST tools + X-Internal-Key<br/>+ X-Request-Id" --> KEYMW --> TOOLS
    LOOP --> GW --> CLAUDE
    CHAT --> DB
    TOOLS --> DB
    TOOLS -- "query embedding" --> COHERE
```

**מי אחראי על מה:**

| רכיב | אחראי על | לא באחריותו |
|------|----------|--------------|
| Angular | דף קטלוג עם תמונות, חלון צ'אט בצד שמאל, כרטיסים, אינדיקציית המתנה, ‏`SessionId` | שום לוגיקה עסקית, אף פעם לא פונה ל-Python |
| .NET | ולידציה, הגבלת קצב, היסטוריה, בניית כרטיסים מהמסד, מימוש ה-Tools, חלופות, embeddings, ‏SQL | קריאה ל-LLM |
| Python | פרומפט, לולאת Tools, טיפול בשגיאות, אימות ומחיקת סימונים | גישה ל-SQL, שמירת מצב בין בקשות |
| SQL | קטלוג, וריאנטים, תמונות, הגדרות, היסטוריה, וקטורים | — |

---

## 2. פריסה ב-GCP
*(D-03, ‏D-19, ‏D-20. האזור ושמות הסודות הם P-21 עד P-24)*

```mermaid
flowchart TB
    U["User browser"]

    subgraph GCP["Google Cloud project (region: me-west1, P-21)"]
        FE["Cloud Run: client<br/>nginx + Angular build (P-23)"]
        API["Cloud Run: backend (.NET)<br/>public, max 2 instances (D-20)"]
        AI["Cloud Run: ai-service (Python)<br/>public, key-protected (P-24)"]
        SQL[("Cloud SQL for SQL Server 2025<br/>Express edition")]
        SM["Secret Manager<br/>anthropic / cohere / internal key / sql conn (P-22)"]
        BUD["Budget alerts 50% / 90% (D-20)"]
    end

    ANT["Anthropic API<br/>spend cap $4 (D-20)"]
    COH["Cohere API"]

    U --> FE
    U -- "XHR /api/chat" --> API
    API -- "X-Internal-Key" --> AI
    AI -- "X-Internal-Key" --> API
    API --> SQL
    AI --> ANT
    API --> COH
    SM -. "env vars" .-> API
    SM -. "env vars" .-> AI
```

**מקומית** *(D-03, ‏P-01)*: ‏`docker compose` מריץ את `sqlserver` (‏`mcr.microsoft.com/mssql/server:2025-latest` עם `MSSQL_PID=Express`), ‏`backend`, ‏`ai-service` ו-`client` (D-27). משתני הסביבה מגיעים מ-`.env` (שלא נכנס למאגר) לפי `.env.example`.

**שיפור עתידי בעדיפות ראשונה (D-24):** ‏ai-service מוגדר עם `--no-allow-unauthenticated`, ו-backend קורא לו עם אסימון זהות של חשבון שירות שיש לו הרשאת `run.invoker`.

---

## 3. מודל נתונים (ER)
*(D-04, ‏D-05, ‏D-11, ‏D-17)*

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
        nvarchar Name UK
    }
    Audiences {
        int Id PK
        nvarchar Name UK
    }
    Colors {
        int Id PK
        nvarchar Name UK
    }
    Sizes {
        int Id PK
        nvarchar Name UK
        int SortOrder UK
    }
    Products {
        int Id PK
        nvarchar Name
        nvarchar Description
        decimal Price
        int CategoryId FK
        int AudienceId FK
        vector Embedding "VECTOR(n), nullable, O-04/O-05"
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
        nvarchar Url
    }
    StoreSettings {
        nvarchar Key PK
        nvarchar Value
    }
    ChatMessages {
        bigint Id PK
        uniqueidentifier SessionId "indexed"
        int UserId "NULL, future (D-18)"
        nvarchar Role "user or assistant"
        nvarchar Content "assistant: with validated markers"
        datetime2 CreatedAt
    }
```

**אילוצים:**
- ‏`UNIQUE(ProductId, SizeId, ColorId)` ב-ProductVariants (D-04).
- ‏`UNIQUE(ProductId, ColorId)` ב-ProductImages (D-05).
- ‏`UNIQUE` על `Name` בכל טבלאות העזר, ועל `Sizes.SortOrder` *(P)*.
- ‏`CHECK (Stock >= 0)` *(P)*.
- אינדקס על `ChatMessages(SessionId, CreatedAt)` *(P)*.
- ‏ChatMessages לא קשורה לקטלוג במפתחות זרים. הסימונים הם טקסט.

---

## 4. מחלקות .NET
*(השמות הם P-04 ו-P-06)*

> **שימו לב:** הסעיף הזה נכתב לפני D-67, ובו פרויקט אחד. המבנה הנכון הוא ארבעה פרויקטים, ‏Shop.Domain, ‏Shop.Services, ‏Shop.Infrastructure ו-Shop.Api (D-66 עד D-69). את הסידור של התרשימים לפי הפרויקטים עושים בכרטיס 0.4.

### 4.1 שכבת ה-API והשירותים

```mermaid
classDiagram
    direction LR

    class ChatController {
        +PostAsync(ChatRequest) ChatResponse
    }
    class ToolsController {
        +GetSchema() ToolSchemasResponse
        +GetFacetsAsync() FacetsResponse
        +ExecuteAsync(name, JsonElement) IActionResult
    }
    class HealthController {
        +GetAsync() IActionResult
    }

    class ChatService {
        +HandleAsync(sessionId, message) ChatResponse
    }
    class IAiServiceClient {
        <<interface>>
        +ChatAsync(history, message) AiChatResult
    }
    class AiServiceClient
    class ChatHistoryStore {
        +GetRecentAsync(sessionId, count) List~HistoryMessage~
        +AppendAsync(sessionId, role, content)
    }
    class ProductCardBuilder {
        +BuildAsync(productIds) List~ProductCard~
    }

    class ToolRegistry {
        +GetSchemas() List~ToolSchema~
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

    class FacetsService {
        +GetAsync() FacetsResponse
    }
    class ProductSearchService {
        +SearchAsync(SearchCriteria) SearchResult
    }
    class AlternativesFinder {
        +FindAsync(SearchCriteria, AlternativeSettings) List~Alternative~
    }
    class CatalogValueResolver {
        +ResolveCategoryId(name) int
        +ResolveAudienceId(name) int
        +ResolveColorId(name) int
        +ResolveSize(name) Size
    }
    class IPriceCalculator {
        <<interface>>
        +GetDisplayPrice(Product) decimal
    }
    class ISettingsService {
        <<interface>>
        +GetAlternativeSettingsAsync() AlternativeSettings
    }
    class IEmbeddingService {
        <<interface>>
        +EmbedDocumentsAsync(texts) List~float[]~
        +EmbedQueryAsync(text) float[]
    }
    class CohereEmbeddingService
    class ImageSelector {
        +Select(images, colorId) string
    }

    ChatController --> ChatService
    ChatService --> ChatHistoryStore
    ChatService --> IAiServiceClient
    ChatService --> ProductCardBuilder
    AiServiceClient ..|> IAiServiceClient
    ProductCardBuilder --> IPriceCalculator
    ProductCardBuilder --> ImageSelector

    ToolsController --> ToolRegistry
    ToolsController --> FacetsService
    ToolRegistry o-- ITool
    SearchProductsTool ..|> ITool
    GetProductDetailsTool ..|> ITool
    SearchProductsTool --> ProductSearchService
    GetProductDetailsTool --> CatalogValueResolver
    GetProductDetailsTool --> IPriceCalculator
    ProductSearchService --> CatalogValueResolver
    ProductSearchService --> AlternativesFinder
    ProductSearchService --> IEmbeddingService
    ProductSearchService --> IPriceCalculator
    AlternativesFinder --> ISettingsService
    CohereEmbeddingService ..|> IEmbeddingService
```

**הערות לתרשים:**
- ‏**`IPriceCalculator`** הוא "המקום האחד" של D-06. כל מחיר שיוצא מ-.NET, בפלט ה-Tools ובכרטיסים, עובר דרכו. פיצ'ר מבצעים בראיון ישנה רק אותו, את הסכמה ואת הפרומפט.
- ‏**`ITool.InputType`** קיים בשביל בדיקת הסנכרון של D-12: הבדיקה משווה את מאפייני `InputType` לשדות שב-`InputSchema`.
- ‏**`CatalogValueResolver`** זורק `ToolValidationException` (עם `error`, ‏`field` ו-`allowed`). ‏`ToolsController` מתרגם אותה ל-400 (D-13).
- ‏**`ImageSelector`** מממש את כלל D-05: תמונה לפי צבע אם קיימת, ואחרת התמונה הכללית. ב-`ProductCardBuilder` נשלח `colorId = null`, כי בשלב הזה יש רק תמונות כלליות.

### 4.2 נתונים ותשתית

```mermaid
classDiagram
    direction LR
    class AppDbContext {
        +Categories DbSet
        +Audiences DbSet
        +Colors DbSet
        +Sizes DbSet
        +Products DbSet
        +ProductVariants DbSet
        +ProductImages DbSet
        +StoreSettings DbSet
        +ChatMessages DbSet
    }
    class Product {
        +Id int
        +Name string
        +Description string
        +Price decimal
        +CategoryId int
        +AudienceId int
        +Embedding vector
        +Variants List~ProductVariant~
        +Images List~ProductImage~
    }
    class ProductVariant {
        +Id int
        +ProductId int
        +SizeId int
        +ColorId int
        +Stock int
    }
    class SeedDataLoader {
        +RunAsync()
    }
    class InternalKeyMiddleware {
        +InvokeAsync(HttpContext)
    }
    class SettingsService
    class ISettingsService {
        <<interface>>
    }

    AppDbContext --> Product
    Product "1" --> "*" ProductVariant
    SeedDataLoader --> AppDbContext
    SeedDataLoader --> IEmbeddingService
    SettingsService ..|> ISettingsService
    SettingsService --> AppDbContext
```

- ‏**`SeedDataLoader`** רץ בעליית השרת: מריץ מיגרציות, ואם Products ריקה, טוען את `SeedData.json`, ממפה שמות למזהים (ונכשל על שם לא מוכר), מחשב embeddings ב-Cohere ושומר (D-07, ‏P-14).
- ‏**`InternalKeyMiddleware`** חל רק על נתיבים שמתחילים ב-`/tools` (D-19).
- ‏**מיפוי VECTOR ב-EF Core** תלוי ב-O-04. אם אין תמיכה ישירה, השאילתה הווקטורית נכתבת ב-SQL גולמי (`FromSql`). זה ייקבע אחרי הבדיקה ביום 1.

---

## 5. מחלקות Python
*(אושר בשלב ב': D-50. השכבה אסינכרונית: D-51)*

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
        +configure_logging(settings)
    }
    class Settings {
        +anthropic_api_key SecretStr
        +internal_api_key SecretStr
        +backend_url
        +llm_provider, llm_model
        +llm_max_tokens = 4096
        +llm_effort = medium
        +llm_timeout_seconds = 30
        +llm prices per MTok
        +max_tool_calls = 5
        +tool_timeout_seconds = 5
    }
    class ChatRequest {
        +history list~HistoryMessage~
        +message str
    }
    class ChatResponse {
        +reply str
        +reply_with_markers str
        +product_ids list~int~
        +outcome str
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
        +stop_reason str
        +text str
        +tool_calls list~ToolCall~
        +raw_content list
        +usage LlmUsage
    }
    class ToolsGateway {
        +ToolsGateway(settings, http=None)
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
        +build_system(facets) str
    }
    class markers {
        +extract_products(text, allowed_ids) MarkerResult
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
    ToolsGateway ..> ToolSystemError : raises
    LlmGateway ..> LlmResponse
    ToolsGateway ..> ToolResult
```

**הערות:**
- ‏**`LlmGateway`** הוא המקום היחיד שמדבר עם ספק LLM (D-02). רק `llm_gateway.py` מייבא את `anthropic`. ‏`AsyncAnthropic`, ‏`max_tokens`, ‏effort ו-timeout מגיעים ממשתני סביבה (D-56).
- ‏**`ChatLoop`** מקבל את התלויות שלו בבנאי. בבדיקות מעבירים לו `FakeLlm` ו-`FakeToolsGateway` (D-50).
- ‏**`ToolsGateway`**:
  - ‏`get_schemas()` טוען בקריאה המוצלחת הראשונה ושומר בזיכרון (D-12). ‏`get_facets()` נקרא **בכל** בקשה (D-09).
  - ‏`call()`: תשובת 400 מוחזרת כ-`ToolResult(is_error=True)`. תשובת 401, ‏404, ‏5xx, ‏timeout או שגיאת רשת זורקת `ToolSystemError` (D-13).
  - הוא עובד עם `httpx2.AsyncClient` (D-52), ושולח `X-Internal-Key` ו-`X-Request-Id` בכל קריאה.
- ‏**`markers.extract_products()`** מחזיר שלושה ערכים: טקסט נקי, טקסט עם הסימונים התקינים בלבד, ורשימת מזהים תקינים (D-15, ‏D-17).
- ‏**`log_setup`**: ‏JSON ל-stdout (python-json-logger). מזהה הבקשה נשמר ב-`ContextVar`, וערכי הסודות מוסתרים (D-53).
- שירות ה-Python **לא שומר שום מצב בין בקשות**, חוץ ממטמון הסכמות.

---

## 6. רכיבי Angular
*(מאושר: D-63, ‏D-64. הפרטים שמסומנים P עדיין פתוחים)*

**מבנה המסך:** כל העמוד הוא קטלוג עם תמונות, בסגנון דפי הבית של חנויות אופנה. הצ'אט הוא חלון בצד שמאל של המסך, מעל הקטלוג.

```
+--------------------------------------------------------------+
| header: store name                                           |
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

```mermaid
classDiagram
    direction LR
    class App {
        root shell: header + catalog + chat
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
    }
    class MessageBubble {
        +message input~ChatMessage~
    }
    class ProductCard {
        +product input~Product~
    }
    class WaitingIndicator {
        +text signal~string~
        -timers
        +ngOnDestroy() clear timers
    }
    class CatalogApi {
        +getProducts() Promise~Product[]~
    }
    class ChatApi {
        +send(sessionId, message) Promise~ChatResponse~
    }
    class errorMessageFor {
        <<function>>
        error -> Hebrew text
    }

    App *-- CatalogPage
    App *-- ChatPanel
    CatalogPage *-- ProductCard
    ChatPanel *-- MessageBubble
    ChatPanel *-- WaitingIndicator
    MessageBubble *-- ProductCard
    CatalogPage --> CatalogApi
    ChatPanel --> ChatApi
    ChatPanel --> errorMessageFor
    CatalogPage --> errorMessageFor
```

- **`App`**: מעטפת בלבד. כותרת, ‏`CatalogPage` ו-`ChatPanel`. בלי לוגיקה. בלי Router, כי יש מסך אחד.
- **`CatalogPage`**: טוען את המוצרים פעם אחת כשהוא עולה (`ngOnInit`), ומציג רשת של `ProductCard`. המודל (הטיפוס ב-`models.ts`) נקרא `Product`, כדי שלא יתנגש בשם הרכיב. מצבי טעינה ושגיאה מוצגים כטקסט.
- **`ProductCard`**: **אותו רכיב** בקטלוג ובתוך הצ'אט. בשני המקומות הנתונים מגיעים מהמסד דרך ה-server, באותו מבנה (D-15).
- **`ChatPanel`**: מה שהיה `ChatPageComponent`. ממוקם בצד שמאל של המסך (`position: fixed`), ונפתח ונסגר עם `toggle()`. ‏`sessionId` מוחזק כאן. איפה הוא נשמר (בזיכרון או ב-`sessionStorage`) עדיין פתוח (P-09).
- **`WaitingIndicator`**: טקסטים לפי זמן בניסוח שתמיד נכון (D-16). "רגע, בודק..." מההתחלה, "עוד רגע..." אחרי 3 שניות, ו"לוקח קצת יותר זמן מהרגיל..." אחרי 8 שניות. הזמנים הם *P*.
- **`CatalogApi` ו-`ChatApi`**: שני הקבצים היחידים שמדברים עם ה-server. ‏`ChatApi` יוצר `X-Request-Id` לכל שליחה (D-47).
- שגיאות 400, ‏429 ו-503 בצ'אט מוצגות כהודעת מערכת בתוך השיחה, עם ה-`message` שהשרת החזיר (D-34).

---

## 7. תרשימי רצף לפי סוג בקשה

> **מזהה בקשה (D-47):** בכל הקריאות בין Angular, ‏.NET ו-Python עובר אותו `X-Request-Id`, שה-client יצר. הוא מופיע במפורש ב-S1, ובשאר התרשימים הוא לא מצויר, כדי לא להעמיס.

### S1. חיפוש עם התאמות (המקרה מהמטלה)
*(D-09, ‏D-10, ‏D-12, ‏D-15, ‏D-17)*

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant NG as Angular
    participant API as .NET /api/chat
    participant DB as SQL Server
    participant PY as Python /chat
    participant T as .NET /tools
    participant CO as Cohere (embeddings only)
    participant LLM as Claude Haiku 5.5

    U->>NG: "white sneakers size 38 up to 300" (Hebrew)
    NG->>NG: show waiting indicator
    NG->>API: POST /api/chat {sessionId, message} + X-Request-Id
    API->>API: rate limit (20/min/IP), length <= 500
    API->>DB: last 10 ChatMessages of session
    API->>PY: POST /chat {history, message} + X-Internal-Key + X-Request-Id
    opt first request since startup
        PY->>T: GET /tools/schema + X-Request-Id
        T-->>PY: tool definitions (cached in memory)
    end
    PY->>T: GET /tools/facets + X-Request-Id
    T->>DB: SELECT names (4 lookup tables)
    T-->>PY: categories, audiences, colors, sizes
    PY->>PY: system = fixed rules + facets at the end
    PY->>LLM: messages + tools (round 1)
    LLM-->>PY: tool_use search_products {category, audience, color, size, maxPrice}
    PY->>T: POST /tools/search_products + X-Request-Id
    T->>T: resolve names -> ids (validate)
    opt text parameter present
        T->>CO: embed query text
        CO-->>T: vector
    end
    T->>DB: single query: WHERE filters (stock > 0) ORDER BY distance or price
    T-->>PY: {matches, alternatives: [], checkedAt}
    PY->>PY: allowed_ids += productIds from result
    PY->>LLM: tool_result (round 2)
    LLM-->>PY: Hebrew text with markers [P12] [P17]
    PY->>PY: extract markers, keep only allowed ids, strip
    PY-->>API: {reply, replyWithMarkers, productIds, outcome: ok}
    API->>DB: save user message + assistant replyWithMarkers
    API->>DB: load products for cards (price via IPriceCalculator)
    API-->>NG: {reply, products}
    NG-->>U: text + product cards
```

### S2. אין התאמה, ולכן חלופות
*(D-11)*

```mermaid
sequenceDiagram
    autonumber
    participant PY as Python
    participant T as .NET SearchProductsTool
    participant S as ProductSearchService
    participant A as AlternativesFinder
    participant ST as SettingsService
    participant DB as SQL Server
    participant LLM as Claude

    LLM-->>PY: tool_use search_products {..., size: 38, maxPrice: 300, strict: []}
    PY->>T: POST /tools/search_products
    T->>S: SearchAsync(criteria)
    S->>DB: main query
    DB-->>S: 0 rows
    S->>A: FindAsync(criteria, settings)
    A->>ST: GetAlternativeSettingsAsync()
    ST->>DB: StoreSettings rows
    ST-->>A: tolerance 15%, size step 1, 1 per type
    A->>DB: query: same filters, size SortOrder +/- 1
    A->>DB: query: same filters, price <= max * 1.15
    A->>DB: query: same filters, any other color
    A-->>S: up to 1 per reason (skip reasons listed in strict)
    S-->>T: {matches: [], alternatives: [...], checkedAt}
    T-->>PY: 200
    PY->>LLM: tool_result
    LLM-->>PY: "No exact match. Alternatives: ... [P12] ... [P17]" (Hebrew)
```

### S3. שאלת המשך: "יש את זה בכחול?"
*(D-10, ‏D-17)*

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant API as .NET
    participant DB as SQL Server
    participant PY as Python
    participant LLM as Claude
    participant T as .NET /tools

    U->>API: "do you have it in blue?" (Hebrew)
    API->>DB: last 10 messages
    Note over API,DB: previous assistant message stored as<br/>"... Cloud Runner [P12] ..."
    API->>PY: history (with markers) + message
    PY->>LLM: history + message + tools
    Note over LLM: "it" = product 12 (from marker).<br/>Prompt rule: re-check stock with a tool.
    LLM-->>PY: tool_use get_product_details {productId: 12}
    PY->>T: POST /tools/get_product_details
    T->>DB: product + variants (live stock)
    T-->>PY: {variants: [...], checkedAt}
    PY->>LLM: tool_result
    LLM-->>PY: "Yes, in blue size 38 is available [P12]" (Hebrew)
    PY-->>API: reply, productIds [12]
```

### S4. שגיאה שהמודל יכול לתקן (400)
*(D-13, ‏D-14)*

```mermaid
sequenceDiagram
    autonumber
    participant LLM as Claude
    participant PY as Python ChatLoop
    participant T as .NET /tools

    LLM-->>PY: tool_use search_products {color: "burgundy"}
    PY->>T: POST /tools/search_products
    T-->>PY: 400 {error: INVALID_VALUE, field: color, allowed: [...]}
    PY->>PY: tool_calls = 1 (limit 5)
    PY->>LLM: tool_result is_error=true + error body
    alt model can map to a valid value
        LLM-->>PY: tool_use search_products {color: "red"}
    else value really does not exist
        LLM-->>PY: Hebrew text: "we have no burgundy, available colors: ..."
    end
```

### S5. תקלת מערכת (המסד לא זמין, או timeout)
*(D-13)*

```mermaid
sequenceDiagram
    autonumber
    participant API as .NET /api/chat
    participant PY as Python ChatLoop
    participant T as .NET /tools
    participant LLM as Claude

    LLM-->>PY: tool_use search_products {...}
    PY->>T: POST /tools/search_products
    alt 5xx, 401, or no answer within TOOL_TIMEOUT_SECONDS
        T--xPY: failure
        PY->>PY: raise ToolSystemError, stop loop
        Note over PY,LLM: model is NOT called again<br/>and never sees the failure
        PY-->>API: {reply: fixed message, productIds: [], outcome: tool_failure}
    end
```

שני מקרים נוספים נראים אותו דבר:
- **חריגה ממספר הקריאות:** כשהלולאה מגיעה ל-`MAX_TOOL_CALLS`, ‏Python מחזיר `outcome: limit_reached` עם הודעה קבועה (D-14).
- **תשובה שנקטעה:** כש-`stop_reason` הוא `max_tokens` או `refusal`, ‏Python מחזיר `outcome: llm_incomplete` עם הודעה קבועה (D-55).

כשל מול Anthropic עצמו מחזיר 500, וה-server מחזיר 503 (D-54).

### S6. בקשה שנדחית ב-.NET
*(D-20)*

```mermaid
sequenceDiagram
    autonumber
    participant NG as Angular
    participant API as .NET /api/chat
    participant PY as Python

    NG->>API: POST /api/chat
    alt more than 20 requests in the last minute from this IP
        API-->>NG: 429 {error: RATE_LIMITED, message}
    else message longer than 500 chars
        API-->>NG: 400 {error: MESSAGE_TOO_LONG, message}
    else Python unreachable / 5xx
        API->>PY: POST /chat
        PY--xAPI: failure
        API-->>NG: 503 {error: AI_UNAVAILABLE, message}
    else none of the above (normal case)
        API->>PY: POST /chat {history, message}
        PY-->>API: {reply, replyWithMarkers, productIds, outcome}
        API-->>NG: 200 {reply, products}
        Note over API,PY: full flow: see S1
    end
    Note over API,PY: in the first two cases<br/>Python and Claude are never called
```

### S7. עליית השרת וטעינת נתוני הדמו
*(D-07, ‏P-14)*

```mermaid
sequenceDiagram
    autonumber
    participant APP as .NET startup
    participant L as SeedDataLoader
    participant DB as SQL Server
    participant CO as Cohere

    APP->>L: RunAsync()
    L->>DB: apply EF Core migrations
    L->>DB: any Products?
    alt database empty
        L->>L: read SeedData.json (names, not ids)
        L->>DB: insert lookup tables + StoreSettings
        L->>L: map names -> ids, fail on unknown name
        L->>CO: embed product texts (batch)
        CO-->>L: vectors
        L->>DB: insert Products (+Embedding), Variants, Images
    else already seeded
        L-->>APP: skip
    end
```

### S8. טעינת דף הקטלוג *(D-63. הנתיב הוא P-28)*

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant NG as Angular CatalogPage
    participant API as .NET /api/products
    participant DB as SQL Server

    U->>NG: open site
    NG->>NG: status = loading
    NG->>API: GET /api/products
    API->>DB: products + variants with stock + images
    API->>API: build cards (price via IPriceCalculator, image via D-05)
    API-->>NG: Product[]
    NG-->>U: grid of product cards
    Note over NG,API: no LLM and no ai-service involved<br/>same card shape as in chat answers (D-15)
```

---

## 8. אלגוריתם החלופות
*(D-11. ההגדרות מגיעות מ-StoreSettings. הקודים הם P-18)*

```mermaid
flowchart TD
    A["SearchAsync(criteria)"] --> B{"matches found?"}
    B -- yes --> R1["return matches, alternatives = []"]
    B -- no --> C["load settings:<br/>tolerance%, sizeStep, perType"]
    C --> D{"size given AND<br/>'size' not in strict?"}
    D -- yes --> D1["same filters, size SortOrder in<br/>[s - step, s + step] minus s, stock > 0<br/>take perType -> SIZE_NEARBY"]
    D -- no --> E
    D1 --> E{"maxPrice given AND<br/>'price' not in strict?"}
    E -- yes --> E1["same filters, maxPrice < price <= maxPrice * (1 + tolerance)<br/>take perType -> PRICE_ABOVE_MAX (overBy)"]
    E -- no --> F
    E1 --> F{"color given AND<br/>'color' not in strict?"}
    F -- yes --> F1["same filters, color != requested, stock > 0<br/>take perType -> OTHER_COLOR"]
    F -- no --> G
    F1 --> G["return matches = [], alternatives"]
```

**כללים קבועים:**
- קטגוריה וקהל נשמרים **תמיד**.
- כל חלופה מרפה **תנאי אחד בלבד**, וכל שאר המסננים נשארים כמו שהם.
- מלאי גדול מ-0 נדרש תמיד.

---

## 9. לולאת ה-Tools ב-Python
*(D-09, ‏D-13, ‏D-14, ‏D-15, ‏D-55, ‏D-57)*

```mermaid
flowchart TD
    S["run(history, message)"] --> F["schemas (cached) + facets = tools_gateway"]
    F -- "ToolSystemError" --> FAIL0["return fixed message,<br/>outcome = tool_failure<br/>(model never called)"]
    F --> P["system = fixed rules + facets"]
    P --> L["response = await llm.complete(system, messages, tools)"]
    L --> SR{"stop_reason is<br/>max_tokens or refusal?"}
    SR -- yes --> INC["return fixed message,<br/>outcome = llm_incomplete"]
    SR -- no --> Q{"response has tool_use?"}
    Q -- no --> M["extract_products(text, allowed_ids)"]
    M --> OK["return reply, reply_with_markers,<br/>product_ids, outcome = ok"]
    Q -- yes --> RAW["append assistant raw_content (unchanged)"]
    RAW --> C{"for each tool_use:<br/>tool_calls + 1 <= MAX_TOOL_CALLS?"}
    C -- no --> LIM["return fixed message,<br/>outcome = limit_reached"]
    C -- yes --> X["result = await tools_gateway.call(name, input)"]
    X -- "ToolSystemError" --> FAIL["return fixed message,<br/>outcome = tool_failure"]
    X -- "ok or is_error" --> AID["allowed_ids += collect_product_ids(result)"]
    AID --> APP["all tool_results of the round<br/>in ONE user message"]
    APP --> L
```

- **ספירה (D-57):** כל `tool_use` נספר כקריאה. כמה Tools באותו סבב רצים לפי הסדר, וכל אחד נספר בנפרד. 5 קריאות מותרות, והשישית מחזירה `limit_reached`.
- **מאיפה מגיעים `allowed_ids` (D-57):** כל `productId` שמופיע ב-`matches`, ב-`alternatives` או בתוצאה של `get_product_details`.
- **כשל מול Anthropic (D-54):** לא נתפס בלולאה. ‏FastAPI מחזיר 500, וה-server מחזיר 503 `AI_UNAVAILABLE`.

---

## 10. RAG: מתי כן ומתי לא
*(D-25, תרשים ל-README. עונה על שלוש השאלות מהמבחן)*

```mermaid
flowchart LR
    Q["Customer question"] --> SPLIT{"What kind of data<br/>does the answer need?"}
    SPLIT -- "free description<br/>'something for a wedding'" --> RAG["Semantic retrieval<br/>(VECTOR_DISTANCE on<br/>product descriptions)"]
    SPLIT -- "stock, price, size, color<br/>(live data)" --> TOOL["SQL via tools<br/>at question time<br/>NEVER from vectors or old text"]
    RAG --> FILTER["filtered in the same SQL query<br/>(WHERE before ORDER BY)"]
    TOOL --> FILTER
    FILTER --> ANS["Answer grounded only<br/>in tool results + checkedAt"]
```
