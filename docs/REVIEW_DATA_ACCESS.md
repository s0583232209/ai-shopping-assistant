# סקירה לחוות דעת: מבנה שכבת השרת וגישה לנתונים (.NET)

> **מטרת המסמך:** לבקש חוות דעת ממומחים על בחירה אחת: איך לבנות את השכבות ואת הגישה לנתונים בשרת ה-.NET.
> **ההחלטה הזמנית:** אפשרות ג', ‏Repository לכל תחום (D-41). היא עשויה להשתנות לפי חוות הדעת.
> המסמך עומד בפני עצמו. אין צורך לקרוא את שאר המסמכים כדי להבין אותו.

---

## 1. ההקשר

### הפרויקט

- **מטלת בית** למשרת Fullstack & AI: עוזר קניות בעברית חופשית לחנות אופנה. הלקוח כותב, למשל, "נעלי ספורט לבנות במידה 38 עד 300 ש"ח", והמערכת עונה **רק** לפי מלאי ומחירים אמיתיים מהמסד.
- **הרכיבים:**
  - ‏Angular, שפונה רק ל-.NET.
  - ‏.NET 10 (ASP.NET Core): נקודת הכניסה, בעל הנתונים, ומממש "Tools" שמודל השפה קורא להם.
  - ‏Python (FastAPI): מנהל את השיחה מול ה-LLM (Claude), וניגש לנתונים רק דרך ה-Tools של .NET.
  - ‏SQL Server 2025.
  - פריסה ב-Google Cloud Run.
- **היקף:** 4 ימי עבודה, כולל בדיקות ופריסה. עומק עדיף על רוחב.
- **בראיון ההמשך:** המפתח יתבקש להסביר כל שורה ולהוסיף **פיצ'ר קטן בזמן אמת**.

### גודל המערכת בצד ה-.NET

- **כ-9 טבלאות:**
  - קטלוג: Categories, ‏Audiences, ‏Colors, ‏Sizes, ‏Products, ‏ProductVariants (מלאי לכל מידה וצבע), ‏ProductImages
  - StoreSettings
  - ChatMessages
- **שני Tools לקריאה בלבד:**
  - `search_products`: סינון לפי קטגוריה, קהל, מידה, צבע, מחיר מקסימלי ותיאור חופשי. כשאין התאמה, הוא מחשב "חלופות" (מידה סמוכה, מחיר עד 15% מעל, צבע אחר).
  - `get_product_details`: פרטי מוצר וטבלת מלאי.
- **נתיב צ'אט אחד:** שומר היסטוריה, קורא לשירות ה-Python ובונה כרטיסי מוצר מהמסד.
- **כתיבה למסד:** כמעט אין. רק שמירת הודעות צ'אט, וטעינת נתוני דמו בעלייה.

### החלטות שכבר התקבלו ומגבילות את הבחירה

1. **שכבות מופרדות** (כמה פרויקטים), בסגנון Clean Architecture. המטרה היא שהפרדת השכבות, היפוך התלות וה-DI יבואו לידי ביטוי מובהק.
2. **EF Core** לגישה לנתונים (מיגרציות ו-LINQ), אלא אם מקרה מסוים מסובך מאוד.
3. **מקרה שייתכן שיחייב SQL גולמי:** דירוג סמנטי עם `VECTOR_DISTANCE` של SQL Server 2025, בתוך אותה שאילתה שמסננת ב-`WHERE`. עוד לא ידוע אם EF Core תומך בזה ישירות.
4. **לוגיקה שחשוב לבדוק היטב** ובמהירות: החיפוש וחישוב החלופות. רצוי שהבדיקות שלה ירוצו בלי מסד אמיתי.
5. **המפתח** חזק ב-SQL ובמסדים רלציוניים, ויש לו ידע טוב ב-.NET.

---

## 2. האפשרויות

לכל אפשרות: מבנה, דוגמת קוד קצרה (אותה פעולה: חיפוש מוצרים במלאי), יתרונות, חסרונות והערכת זמן. **הערכות הזמן הן הערכה גסה ולא מדידה**, ביחס לאפשרות הפשוטה ביותר.

### אפשרות א': פרויקט אחד עם תיקיות לפי נושא

**נפסלה (D-39).** מופיעה כאן רק לשם השוואה.

```
Shop.Api/  Controllers/  Catalog/  Tools/  Chat/  Data/
```

- **יתרונות:** מינימום קבצים והפניות.
- **חסרונות:** ההפרדה בין השכבות היא הסכמה בלבד, והקומפיילר לא אוכף אותה. היפוך התלות לא נראה לעין.

### אפשרות ב': ‏Clean Architecture "קלה", עם `IAppDbContext`

```
Shop.Domain          entities
Shop.Application     services + interfaces (IAppDbContext, IEmbeddingService, IAiServiceClient)
Shop.Infrastructure  AppDbContext : IAppDbContext, migrations, external clients
Shop.Api             controllers, middleware, Program.cs (composition root)
```

```csharp
// Shop.Application
public interface IAppDbContext
{
    DbSet<Product> Products { get; }
    DbSet<ProductVariant> ProductVariants { get; }
    // ...
}

public class ProductSearchService(IAppDbContext db)
{
    public Task<List<Product>> SearchAsync(SearchCriteria c) =>
        db.Products
          .Where(p => c.CategoryId == null || p.CategoryId == c.CategoryId)
          .Where(p => p.Variants.Any(v => v.Stock > 0
                     && (c.SizeId == null || v.SizeId == c.SizeId)
                     && (c.ColorId == null || v.ColorId == c.ColorId)))
          .OrderBy(p => p.Price)
          .ToListAsync();
}
```

- **יתרונות:**
  - השאילתה יושבת ליד הלוגיקה, ואפשר לקרוא את הכול במקום אחד.
  - אין שכבת עטיפה מעל EF.
  - דפוס מוכר (למשל בתבנית ה-Clean Architecture של Jason Taylor).
  - מעט קבצים.
- **חסרונות:**
  - Application תלוי ב-EF Core, כי `DbSet` ו-`ToListAsync` הם טיפוסים ופונקציות של EF. טהרנים רואים בזה "דליפה".
  - **בדיקות:** קשה לדמות `DbSet` עם LINQ אסינכרוני. בפועל צריך מסד בדיקה (InMemory, ‏SQLite או SQL Server בקונטיינר).
  - **InMemory לא יתמוך ב-`VECTOR_DISTANCE`,** ולכן הבדיקות של החיפוש הסמנטי ירוצו בכל מקרה מול SQL Server אמיתי.
  - אם יידרש SQL גולמי לשאילתה הווקטורית, הוא ייכתב בתוך Application, והדליפה תגדל.
- **זמן נוסף:** בסיס ההשוואה של אפשרויות השכבות.

### אפשרות ג': ‏Repository לכל תחום _(הבחירה הזמנית)_

```
Shop.Domain          entities
Shop.Application     services + interfaces:
                       ICatalogRepository      (search, alternatives queries, details, facets, name lookups)
                       IChatHistoryRepository  (recent messages, append)
                       ISettingsRepository     (StoreSettings)
                       IEmbeddingService, IAiServiceClient
Shop.Infrastructure  AppDbContext, CatalogRepository, ChatHistoryRepository, SettingsRepository,
                     migrations, external clients
Shop.Api             controllers, middleware, Program.cs
```

```csharp
// Shop.Application
public interface ICatalogRepository
{
    Task<List<Product>> FindInStockAsync(SearchCriteria c);
    Task<List<Product>> FindNearbySizeAsync(SearchCriteria c, int sizeStep);
    // ...
}

public class ProductSearchService(ICatalogRepository catalog, AlternativesFinder alternatives)
{
    public async Task<SearchResult> SearchAsync(SearchCriteria c)
    {
        var matches = await catalog.FindInStockAsync(c);
        return matches.Count > 0
            ? SearchResult.WithMatches(matches)
            : SearchResult.WithAlternatives(await alternatives.FindAsync(c));
    }
}

// Shop.Infrastructure
public class CatalogRepository(AppDbContext db) : ICatalogRepository
{
    public Task<List<Product>> FindInStockAsync(SearchCriteria c) =>
        db.Products.Where(/* same LINQ as option B */).ToListAsync();
}
```

- **יתרונות:**
  - Application לא מכיר את EF Core בכלל. השכבות נקיות, והקומפיילר אוכף את זה.
  - השאילתה הווקטורית, גם אם תהיה SQL גולמי, יושבת ב-Infrastructure, במקום הטבעי שלה.
  - **בדיקות מהירות:** את הלוגיקה של החיפוש והחלופות בודקים מול Repository מדומה, בלי מסד. את השאילתות עצמן בודקים בבדיקות אינטגרציה מול SQL Server.
  - שלושה ממשקים בלבד, לפי תחום ולא לפי טבלה, כך שלא נוצרת שכבה שרק עוטפת את EF.
- **חסרונות:**
  - השאילתה רחוקה מהלוגיקה. כדי להבין את החיפוש פותחים שני קבצים.
  - קבצים נוספים: שלושה ממשקים ושלושה מימושים.
  - **סכנה שהלוגיקה העסקית "תזלוג" ל-Repository.** למשל, אם כלל "מידה ±1" ייכתב בתוך השאילתה. צריך משמעת: ה-Repository מקבל פרמטרים, וה-Application מחליט מה הם.
  - יש מי שרואים ב-Repository מעל EF Core דפוס מיותר, כי EF כבר מממש Repository ו-Unit of Work.
- **זמן נוסף, לעומת ב':** כשעה עד שעתיים.

### אפשרות ד': ‏Repository לכל טבלה (וגם Unit of Work)

```
IProductRepository, IProductVariantRepository, ICategoryRepository, IColorRepository,
ISizeRepository, IChatMessageRepository, ISettingsRepository, ... + IUnitOfWork
```

- **יתרונות:** הדפוס ה"קלאסי" מהספרים. ‏Application נקי מ-EF.
- **חסרונות:**
  - הרבה קבצים (כ-8 ממשקים ו-8 מימושים).
  - הרבה מתודות CRUD שאין בהן צורך, כי המערכת כמעט לא כותבת.
  - שאילתות שחוצות טבלאות (מוצר עם וריאנטים) לא שייכות באופן טבעי ל-Repository אחד.
  - נחשב היום לעיתים קרובות ל-over-engineering מעל EF Core.
- **זמן נוסף, לעומת ב':** כשעתיים עד ארבע שעות.

### אפשרות ה': ‏CQRS עם handlers (בסגנון MediatR)

```
Shop.Application/Catalog/SearchProducts/SearchProductsQuery.cs
Shop.Application/Catalog/SearchProducts/SearchProductsHandler.cs   (uses IAppDbContext)
Shop.Application/Chat/SendMessage/SendMessageCommand.cs ...
```

- **יתרונות:**
  - כל פעולה היא מחלקה קטנה ועצמאית.
  - פופולרי מאוד בתבניות Clean Architecture.
  - מאפשר pipeline behaviors (ולידציה ולוג).
- **חסרונות:**
  - עוד שכבת הפניה (`mediator.Send(...)`) שצריך להסביר.
  - עוד תלות חיצונית. **שווה לבדוק את מצב הרישוי של הספריות הנפוצות בתחום לפני בחירה.**
  - עם שני Tools ונתיב אחד, התועלת קטנה.
- **זמן נוסף, לעומת ב':** כשעה עד שלוש שעות, ועוד זמן הכנה להסבר.

### אפשרות ו': ‏Vertical Slice Architecture

```
Features/SearchProducts/  (endpoint + query + handler + EF access, all in one folder)
Features/GetProductDetails/
Features/Chat/
```

- **יתרונות:** כל פיצ'ר במקום אחד, וזה נוח מאוד להוספת פיצ'ר בזמן אמת בראיון. מעט הפשטות.
- **חסרונות:** לא עונה על הדרישה של שכבות מופרדות (החלטה 1 בסעיף 1). פחות מוכר למראיינים מסוימים.

### מחוץ לדיון: ‏Dapper או ADO.NET במקום EF Core

נפסל (D-32), כי הרצון הוא להראות EF Core. ייתכן שיהיה בשימוש **רק** לשאילתה הווקטורית, אם EF לא יתמוך בה.

---

## 3. טבלת השוואה

| קריטריון                                | ב' קלה                      | **ג' לפי תחום**                 | ד' לפי טבלה | ה' CQRS                    |
| --------------------------------------- | --------------------------- | ------------------------------- | ----------- | -------------------------- |
| הפרדת שכבות שהקומפיילר אוכף             | חלקית (Application מכיר EF) | **מלאה**                        | מלאה        | חלקית (handlers מכירים EF) |
| ‏DI והיפוך תלות לעין                    | כן                          | **כן**                          | כן          | כן                         |
| מספר קבצים נוספים                       | מינימלי                     | **בינוני**                      | גבוה        | בינוני-גבוה                |
| קריאות: השאילתה ליד הלוגיקה             | כן                          | **לא**                          | לא          | כן                         |
| בדיקת לוגיקה בלי מסד                    | קשה                         | **קל**                          | קל          | קשה                        |
| מקום טבעי לשאילתה הווקטורית (SQL גולמי) | לא                          | **כן**                          | כן          | לא                         |
| סיכון ל-over-engineering בעיני מראיין   | נמוך                        | **נמוך-בינוני**                 | גבוה        | בינוני                     |
| הוספת פיצ'ר בזמן אמת בראיון             | מהיר                        | **בינוני** (ממשק, מימוש, שירות) | איטי        | בינוני                     |
| זמן נוסף, לעומת ב' (הערכה)              | —                           | **1–2 שעות**                    | 2–4 שעות    | 1–3 שעות                   |

---

## 4. הנימוק לבחירה הזמנית (ג')

1. **שכבות נקיות באמת.** ‏Application לא מכיר EF, ולכן ההפרדה וה-DI מובהקים, כפי שהמפתח ביקש.
2. **הלוגיקה החשובה ביותר נבדקת מהר.** החלופות והחיפוש נבדקים בלי מסד. זה הנושא שהמטלה מדגישה ("להתנהג הגיונית כשאין מה להציע").
3. **מקום טבעי ל-SQL גולמי**, אם השאילתה הווקטורית תחייב אותו.
4. **לא לפי טבלה,** כדי לא לייצר עטיפה מיותרת מעל EF Core.

**המחיר שאנחנו מקבלים:** השאילתה רחוקה מהלוגיקה, יש קבצים נוספים, וצריך משמעת כדי שהלוגיקה העסקית לא תזלוג ל-Repository.

---

## 5. שאלות למומחים

1. **בפרויקט בגודל הזה** (כ-9 טבלאות, שני Tools, 4 ימים), האם שכבות מופרדות בסגנון Clean Architecture נתפסות אצל מראיינים כיתרון, או כ-over-engineering?
2. **Repository לכל תחום מעל EF Core** (אפשרות ג'): האם זה נחשב היום פרקטיקה סבירה, או anti-pattern? האם עדיף `IAppDbContext` (ב'), ולקבל את התלות ב-EF בשכבת Application?
3. **איך הייתם בודקים** את הלוגיקה של החיפוש והחלופות? ‏Repository מדומה, ‏EF InMemory, ‏SQLite, או SQL Server בקונטיינר (למשל Testcontainers)?
4. **השאילתה הווקטורית** (`VECTOR_DISTANCE` עם סינון ב-`WHERE`): אם EF Core לא תומך בה ישירות, איפה נכון לשים SQL גולמי, ובאיזה כלי (`FromSql`, ‏Dapper)?
5. **CQRS עם handlers** (אפשרות ה'): האם הייתם מוסיפים את זה כאן כדי להראות ידע, או שזה מעמיס בלי תועלת?
6. **"פיצ'ר בזמן אמת" בראיון:** איזו מהאפשרויות הייתם מעדיפים, בהנחה שהפיצ'ר יהיה למשל Tool חדש או שדה מבצע במחיר?
7. **הערות נוספות** על המבנה, כולל דברים שלא שאלנו עליהם.
