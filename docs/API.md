# חוזי ה-API בין הרכיבים

> **מעמד:** המבנה הכללי נגזר מהחלטות (D-01, D-09, D-10, D-11, D-13, D-15, D-17, D-19, D-20). **שמות הנתיבים והשדות הם הצעה P-07**, אלא אם מצוין אחרת. שינוי בחוזה משנה את הקובץ הזה ואת שני הצדדים.
> כל הגופים בפורמט JSON. ‏`camelCase` בשדות. תאריכים בפורמט ISO 8601 UTC עם `Z`.

## מפת הקריאות

```
Angular ──► .NET   POST /api/chat                 (ציבורי, עם הגבלת קצב)
Angular ──► .NET   GET  /api/products             (ציבורי, D-63)
.NET    ──► Python POST /chat                     (X-Internal-Key)
Python  ──► .NET   GET  /tools/schema             (X-Internal-Key)
Python  ──► .NET   GET  /tools/facets             (X-Internal-Key)
Python  ──► .NET   POST /tools/{toolName}         (X-Internal-Key)
.NET    ──► Cohere embeddings API                 (מפתח Cohere)
Python  ──► Anthropic Messages API                (מפתח Anthropic)
```

**מזהה בקשה (D-47):** כל הקריאות בין client, ‏server ו-ai-service נושאות את הכותרת `X-Request-Id`. ה-client יוצר אותו לכל שליחה, וכל שכבה מעבירה אותו הלאה כמו שהוא:
```
Angular --X-Request-Id: abc--> .NET /api/chat --X-Request-Id: abc--> Python /chat
Python  --X-Request-Id: abc--> .NET /tools/*
```

---

## 1. ‏Angular ← .NET

### `POST /api/chat`
**כותרות:** ‏`X-Request-Id`: מזהה חדש שה-client יוצר לכל שליחה (D-47). ה-server מעביר אותו כמו שהוא ל-ai-service. *(P: אם הוא חסר, ה-server יוצר מזהה חדש, כמו ב-ai-service)*

**בקשה:**
```json
{ "sessionId": "8f1c2e3a-...-uuid", "message": "אני מחפשת נעלי ספורט לבנות במידה 38 עד 300" }
```
| שדה | חוקים |
|-----|-------|
| `sessionId` | חובה. ‏UUID שנוצר ב-Angular לכל לשונית (D-18, ‏P-09) |
| `message` | חובה. 1 עד 500 תווים אחרי חיתוך רווחים (D-20) |

**תשובה 200:**
```json
{
  "reply": "<Hebrew text from the model, markers already removed>",
  "products": [
    {
      "productId": 12,
      "name": "Cloud Runner",
      "price": 279,
      "imageUrl": "assets/products/12.jpg",
      "availableSizes": ["37", "38", "39"],
      "availableColors": ["לבן", "כחול"]
    }
  ]
}
```
- ‏`products` נבנים ב-.NET מהמסד, לפי `productIds` ש-Python החזיר (D-15).
- המחיר מגיע מהמקום האחד שמחשב מחיר (D-06).
- ‏`imageUrl` מגיע לפי כלל הבחירה של D-05. אם אין תמונה מתאימה, הערך הוא מחרוזת ריקה, וה-client מציג placeholder (D-130).
- ‏`availableSizes` ו-`availableColors` כוללים רק ערכים עם מלאי גדול מ-0 *(P)*.

**שגיאות** *(P-12, P-16)*. כל גוף שגיאה הוא `ProblemDetails`, ושדות החוזה (`error`, ‏`message`) יושבים ברמה העליונה (D-73). לדוגמה:
```json
{ "type": "...", "title": "Bad Request", "status": 400, "error": "MESSAGE_TOO_LONG", "message": "<fixed Hebrew text>" }
```
בטבלה מופיעים רק שדות החוזה:
| קוד | גוף | מתי |
|-----|-----|-----|
| 400 | `{ "error": "INVALID_REQUEST", "message": "..." }` | שדה חסר, או `sessionId` לא תקין |
| 400 | `{ "error": "MESSAGE_TOO_LONG", "message": "..." }` | יותר מ-500 תווים |
| 429 | `{ "error": "RATE_LIMITED", "message": "<fixed Hebrew text>" }` | יותר מ-20 הודעות בדקה מאותה כתובת IP |
| 503 | `{ "error": "AI_UNAVAILABLE", "message": "<fixed Hebrew text>" }` | שירות ה-Python לא זמין, או החזיר שגיאה |

> תקלות בתוך הלולאה (Tool נכשל, או חריגה ממספר הקריאות) **אינן** שגיאת HTTP כלפי Angular. ‏Python מחזיר `reply` עם הודעה קבועה, ו-`outcome` מתאים (סעיף 2).

### `GET /api/products` (D-63, ‏D-76)
מחזיר את מוצרי הקטלוג לדף הבית.

**תשובה 200:** מערך באותו מבנה של `products` בתשובת `/api/chat`:
```json
[
  { "productId": 12, "name": "Cloud Runner", "price": 279, "imageUrl": "...",
    "availableSizes": ["37", "38", "39"], "availableColors": ["לבן", "כחול"] }
]
```
- נבנה באותו מקום שבונה את כרטיסי הצ'אט. המחיר לפי D-06, והתמונה לפי D-05.
- מחזיר את **כל** המוצרים, בלי עימוד (D-76).
- בלי הגבלת קצב, כי אין בו קריאה ל-LLM (D-76).

### `GET /health`
החזרת 200 `{ "status": "ok" }` אם יש חיבור למסד, ואחרת 503 *(P-11)*.

---

## 2. ‏.NET ← Python

### `POST /chat` (כותרת `X-Internal-Key` חובה, D-19)
**בקשה:**
```json
{
  "history": [
    { "role": "user",      "content": "יש נעלי ריצה לבנות?" },
    { "role": "assistant", "content": "<Hebrew text with validated markers, e.g. ... Cloud Runner [P12] ...>" }
  ],
  "message": "יש את זה בכחול?"
}
```
- ‏`history` כולל עד 10 הודעות אחרונות, מהישנה לחדשה (D-17).
- תשובות העוזר בהיסטוריה **כוללות** סימונים שעברו אימות.

**תשובה 200:**
```json
{
  "reply": "<clean Hebrew text, markers removed>",
  "replyWithMarkers": "<same text, validated markers kept>",
  "productIds": [12],
  "outcome": "ok"
}
```
| שדה | משמעות |
|-----|--------|
| `reply` | מוצג ללקוח |
| `replyWithMarkers` | נשמר ב-`ChatMessages.Content` (D-17) |
| `productIds` | רק מזהים שהופיעו בתוצאות Tools באותה שאלה, בלי כפילויות, לפי סדר ההופעה בטקסט (D-15) |
| `outcome` | `ok`, או `tool_failure` (תקלת מערכת ב-Tool, D-13), או `limit_reached` (חריגה מ-`MAX_TOOL_CALLS`, D-14), או `llm_incomplete` (המודל עצר עם `max_tokens` או `refusal`, D-55). בכל מה שאינו `ok`, ‏`reply` הוא הודעה קבועה מהקוד ו-`productIds` ריק. ה-server מתייחס לכל הערכים שאינם `ok` באותה צורה: שומר ומעביר (D-35) |

**שגיאות:**
- 401 בלי מפתח תקין.
- 422 לגוף לא תקין (ברירת המחדל של FastAPI, ‏D-31).
- 500 כשיש כשל מול ספק ה-LLM (D-54).
- ‏5xx מתורגם ב-.NET ל-503 `AI_UNAVAILABLE` (D-34).

**כותרות:** ‏`X-Request-Id` עובר מה-server ל-ai-service, ומשם לכל קריאה ל-`/tools/*`. אם הוא חסר, ai-service יוצר מזהה חדש (D-53).

### `GET /health`
מחזיר 200 `{ "status": "ok" }`.

---

## 3. ‏Python ← .NET (נתיבי Tools, כולם עם `X-Internal-Key`)

**כותרות:** כל הקריאות בסעיף הזה נשלחות גם עם `X-Request-Id`: אותו מזהה שהגיע ל-ai-service ב-`POST /chat` (D-47). ה-server רושם אותו בכל שורת לוג.

### `GET /tools/schema` (D-12)
```json
{
  "tools": [
    {
      "name": "search_products",
      "description": "<English description for the model>",
      "input_schema": { "type": "object", "properties": { "...": "..." } }
    },
    {
      "name": "get_product_details",
      "description": "...",
      "input_schema": { "...": "..." }
    }
  ]
}
```
הפורמט של כל פריט תואם בדיוק להגדרת Tool ב-Anthropic Messages API (`name`, ‏`description`, ‏`input_schema`). כך Python מעביר את הרשימה כמו שהיא.

### `GET /tools/facets` (D-09)
```json
{
  "categories": ["נעלי ספורט", "חולצות"],
  "audiences":  ["נשים", "גברים", "ילדים"],
  "colors":     ["לבן", "שחור", "כחול"],
  "sizes":      ["36", "37", "38", "XS", "S", "M"]
}
```
- ‏`sizes` ממוינות לפי `SortOrder`. השאר ממוינים לפי שם (D-94).

### `POST /tools/search_products` (D-10, ‏D-11)
**קלט** (כל השדות אופציונליים):
```json
{
  "category": "נעלי ספורט",
  "audience": "נשים",
  "size": "38",
  "color": "לבן",
  "maxPrice": 300,
  "text": "לריצה",
  "strict": ["price"],
  "limit": 5
}
```
| שדה | חוקים |
|-----|-------|
| `category`, ‏`audience`, ‏`size`, ‏`color` | אם נשלחו, חייבים להתאים בדיוק לשם בטבלה. אחרת מוחזר 400 `INVALID_VALUE` עם `allowed` |
| `maxPrice` | מספר גדול מ-0. אחרת מוחזר 400 `INVALID_VALUE` עם `field: "maxPrice"` (D-100) |
| `text` | טקסט חופשי למה שאין לו פרמטר (אירוע, סגנון, שימוש). אם נשלח, התוצאות מדורגות לפי דמיון וקטורי, אחרי כל הסינונים. הוא אף פעם לא מסנן (D-08, ‏D-114). טקסט ריק או רק רווחים נחשב כאילו לא נשלח |
| `strict` | מערך שכל ערך בו מתוך `size`, ‏`price`, ‏`color`. אחרת מוחזר 400 `INVALID_STRICT` |
| `limit` | ברירת מחדל 5, טווח 1 עד 10. מחוץ לטווח מוחזר 400 `INVALID_VALUE` עם `field: "limit"` (D-100) |

**תשובה 200, כשיש התאמות:**
```json
{
  "matches": [
    { "productId": 12, "name": "Cloud Runner", "price": 279,
      "category": "נעלי ספורט", "audience": "נשים",
      "availableSizes": ["37", "38", "39"], "availableColors": ["לבן", "כחול"] }
  ],
  "alternatives": [],
  "checkedAt": "2026-12-07T20:12:05Z"
}
```

**תשובה 200, כשאין התאמה:** החלופות מחושבות תמיד (D-11):
```json
{
  "matches": [],
  "alternatives": [
    { "productId": 12, "name": "Cloud Runner", "price": 279, "reason": "SIZE_NEARBY",     "sizes": ["37", "39"] },
    { "productId": 17, "name": "Street Pro",   "price": 329, "reason": "PRICE_ABOVE_MAX", "overBy": 29 },
    { "productId": 12, "name": "Cloud Runner", "price": 279, "reason": "OTHER_COLOR",     "colors": ["כחול", "שחור"] }
  ],
  "checkedAt": "2026-12-07T20:12:05Z"
}
```
- לכל היותר חלופה אחת מכל `reason` (D-11), והקודים לפי D-101.
- ‏`sizes` ו-`colors`: כל המידות הסמוכות וכל הצבעים האחרים שיש מהם מלאי (D-102).
- סוג שמופיע ב-`strict` לא יחזור.
- אם אין חלופה מסוג מסוים, הוא פשוט לא מופיע.
- אם אין שום חלופה, שני המערכים ריקים.

**השדה `textRanking`** (D-115). מופיע רק כשנשלח `text`:
- `"applied"`: התוצאות (וגם החלופות) ממוינות לפי הקרבה ל-`text`. מוצר בלי embedding יוצא אחרון.
- `"unavailable"`: ‏Cohere לא זמין (אין מפתח, רשת, timeout או שגיאה). התוצאות מסוננות כרגיל, וממוינות לפי מחיר. התשובה עדיין 200.

### `POST /tools/get_product_details` (D-10)
**קלט:** `{ "productId": 12 }`
**תשובה 200:**
```json
{
  "productId": 12, "name": "Cloud Runner", "price": 279,
  "description": "...", "category": "נעלי ספורט", "audience": "נשים",
  "variants": [
    { "size": "37", "color": "לבן",  "stock": 3 },
    { "size": "38", "color": "לבן",  "stock": 0 },
    { "size": "38", "color": "כחול", "stock": 2 }
  ],
  "checkedAt": "2026-12-07T20:12:40Z"
}
```
- ‏`variants` ממוינים לפי צבע, ובתוך כל צבע לפי `SortOrder` של המידה (D-100).

### שגיאות ב-Tools (D-13, הקודים: D-96)
**400: שגיאה שהמודל יכול לתקן.** ‏Python מעביר את הגוף כמו שהוא למודל, כ-`tool_result` עם `is_error: true`. הגוף הוא `ProblemDetails`, עם שדות החוזה ברמה העליונה (D-73):
```json
{ "type": "...", "title": "Bad Request", "status": 400,
  "error": "INVALID_VALUE", "field": "color", "message": "Unknown color", "allowed": ["לבן", "שחור", "כחול"] }
```
| קוד | מתי |
|-----|-----|
| `INVALID_VALUE` | ערך שלא קיים בטבלה |
| `MISSING_FIELD` | שדה חובה חסר (`productId`) |
| `INVALID_STRICT` | ערך לא חוקי ב-`strict` |
| `NOT_FOUND` | ‏`productId` לא קיים |

**404:** שם Tool לא מוכר ב-`POST /tools/{name}`. ‏Python מתייחס אליו כתקלת מערכת.
**401:** בלי `X-Internal-Key` תקין. זה באג קונפיגורציה, ו-Python מתייחס אליו כתקלת מערכת.
**5xx או timeout של יותר מ-`TOOL_TIMEOUT_SECONDS`:** תקלת מערכת. המודל **לא** מקבל אותה. ‏Python מחזיר `outcome: "tool_failure"`.
