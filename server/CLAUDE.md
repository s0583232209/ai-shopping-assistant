# CLAUDE.md: server (.NET)

> בנוסף ל-CLAUDE.md הראשי. כאן רק כללים שרלוונטיים לשכבה הזו.
> מאושר (D-79). שינוי בקובץ דורש אישור, ונרשם ב-`docs/DECISIONS.md`.
> הפירוק המלא ב-`docs/SPEC.md` §4, ובתרשימים ב-`docs/ARCHITECTURE.md` §4 ו-§8.

## כתיבת קוד (D-84)
- **חריג (D-98):** בפרויקטי הבדיקות (`Shop.Services.Tests`, ‏`Shop.Infrastructure.Tests`), ‏Claude Code כותב לקבצים. קוד הייצור נשאר אצל המשתמש.
- **חריג (D-116):** את קובץ נתוני הדמו, `Shop.Infrastructure/Data/SeedData.json`, ‏Claude Code מעדכן, והמשתמש עובר על ה-diff. זה קובץ נתונים, לא קוד.
- **Claude Code לא כותב לקבצים בשכבה הזו.** הקוד מוצג בצ'אט, מוכן להעתקה, עם נתיב מלא והסבר ברור לכל חלק. המשתמש מעתיק ומריץ את הפקודות.
- מותר לקרוא קבצים, ולהריץ `dotnet build` ו-`dotnet test` כדי לבדוק.

## מבנה (D-67, ‏D-71)
- ארבעה פרויקטים. ההפניות ביניהם הן האכיפה, ו**אסור להוסיף הפניה** שלא מופיעה כאן:
  - `Shop.Domain`: לא מפנה לשום דבר.
  - `Shop.Services`: מפנה רק ל-Domain.
  - `Shop.Infrastructure`: מפנה ל-Services ול-Domain.
  - `Shop.Api`: מפנה ל-Services, ול-Infrastructure רק בשביל `AddInfrastructure()`.
- התיקיות בסגנון Car-Rental: `Classes`, ‏`Interfaces`, ‏`DTOs`, ‏`Exceptions`. הסיומת `Dto` (D-79).

## Services לא יודע שום דבר על המסד (D-74)
- רק `Shop.Infrastructure` ניגש למסד. ‏Services לא יודע אם מתחת יש SQL Server, ‏MySQL, ‏MongoDB או קובץ JSON.
- **אין** ב-Services חבילה של EF Core או של SqlClient.
- ממשקי ה-Repository **לא** חושפים `IQueryable`, ‏`DbSet`, ‏`Expression` או SQL. נכנסים אובייקטים פשוטים, ויוצאים ישויות או DTOs.
- חיפוש מוצרים = `ICatalogRepository.SearchAsync(ProductQuery)` אחד. לוגיקת החלופות ב-`AlternativesFinder` רק בונה `ProductQuery` חדש. **לא מוסיפים מתודת Repository לכל סוג חלופה.**
- הדירוג הווקטורי כתוב ב-LINQ, עם `EF.Property<Vector>(...).CosineDistance(...)` (D-114). הטיפוס `Vector` של pgvector מופיע רק ב-Infrastructure. בלי SQL גולמי.

## Domain (D-66)
- מחלקות C# רגילות. בלי attributes ובלי לוגיקה.
- כל הגדרות המסד (מפתחות, אינדקסים, ‏UNIQUE, ‏CHECK, ‏VECTOR) ב-`Infrastructure/Data/Configurations/`, קובץ לכל ישות.

## ממשקים (D-72)
- ממשק רק בגבול: מסד, שירות חיצוני, כמה מימושים (`ITool`), או המקום האחד למחיר (`IPriceCalculator`).
- שירות לוגיקה עם מימוש אחד נרשם כמחלקה רגילה, בלי ממשק.

## מחיר וכרטיסים (D-06, ‏D-15, ‏D-76)
- כל מחיר שיוצא מה-server עובר דרך `IPriceCalculator`.
- סינון המחיר ב-`CatalogRepository` משתמש בעמודה `Price`. **שינוי בחישוב המחיר מחייב שינוי בשני המקומות.** יש על זה הערה בשניהם.
- כרטיסים נבנים רק ב-`ProductCardBuilder`, גם לצ'אט וגם לקטלוג.

## Controllers ושגיאות (D-29, ‏D-73)
- Controller דק: מקבל, קורא לשירות אחד, מחזיר. אין בו לוגיקה.
- שגיאה = חריגה מ-`Shop.Services/Exceptions/`. ‏`GlobalExceptionHandler` מתרגם אותה ל-`ProblemDetails`, עם שדות החוזה (`error`, ‏`message`, ‏`field`, ‏`allowed`) ברמה העליונה.
- 500 יוצא **בלי** פרטים פנימיים, והחריגה נרשמת בלוג.

## DI (D-77)
- תלוי במסד: Scoped. בלי מצב: Singleton. לקוחות HTTP: רק דרך `AddHttpClient<I, T>()`.
- אסור ש-Singleton יקבל שירות Scoped או לקוח HTTP.
- **אין רישום ב-`Program.cs`** (D-147). שני מקומות בלבד:
  - `AddInfrastructure()`: המסד, ה-Repositories, הלקוחות, וגם שכבת Services (שירותים, Tools, ‏`ChatOptions`).
  - `AddApi()` ב-`Shop.Api/Extensions/`: מה ששייך ל-ASP.NET (Controllers, ‏`GlobalExceptionHandler`, ‏CORS, ‏Forwarded Headers, הגבלת קצב).
- ב-`Program.cs` נשארים רק שתי הקריאות, טעינת נתוני הדמו וסדר ה-pipeline.

## Tool חדש (D-12)
- מחלקה ב-`Shop.Services/Tools/` שמממשת `ITool`, עם סכמה כתובה ביד, ו-record קלט.
- שורה אחת ב-`AddInfrastructure()` (D-147): `services.AddScoped<ITool, NewTool>();`.
- בדיקת יחידה, ובדיקת הסנכרון בין הסכמה ל-record חייבת לעבור.
- ai-service לא משתנה.

## סודות בפיתוח מקומי (D-90, ‏D-95)
- מחוץ ל-docker compose: מחרוזת החיבור (`ConnectionStrings:Default`), ‏`INTERNAL_API_KEY` ו-`Cohere:ApiKey` (D-117) נשמרים ב-`dotnet user-secrets` של `Shop.Api`. בענן ובתוך compose: משתני סביבה.
- אם מחרוזת החיבור או `INTERNAL_API_KEY` חסרים, השרת לא עולה, עם הודעה ברורה.
- **בלי `Cohere:ApiKey` השרת כן עולה:** החיפוש עובד בלי דירוג לפי `text`, ו-`textRanking` הוא `"unavailable"` (D-115).

## לוגים (D-47, ‏D-71)
- בלי חבילות חדשות: `AddJsonConsole`, ‏`HttpLogging` עם גופים, והלוג של EF Core עם `EnableSensitiveDataLogging`.
- המזהה מ-`X-Request-Id` מופיע בכל שורה (`RequestIdMiddleware`), ועובר ל-ai-service.
- שורות לוג מפורשות: החלופות ולמה, והקריאות ל-Cohere ול-ai-service.
- `X-Internal-Key` ומפתח Cohere לא נרשמים אף פעם.

## בדיקות (D-78)
- `Shop.Services.Tests`: עם fakes כתובים ביד, בלי מסד ובלי ספריית mocking. רצות כברירת מחדל.
- `Shop.Infrastructure.Tests`: מול Postgres של docker compose, במסד נפרד `shop_test` (D-99), עם `[Trait("Category", "Integration")]`. לא רצות כברירת מחדל.
- הרצה רגילה: `dotnet test server/ --filter "Category!=Integration"`.
