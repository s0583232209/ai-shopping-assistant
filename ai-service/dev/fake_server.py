# שרת מדומה ל-/tools/* של ה-server (D-65). כלי פיתוח זמני, מקומי בלבד, עד שה-server יממש את הנתיבים.
# תשובות קבועות לגמרי, בלי היגיון ובלי בדיקת מפתח. הנתונים הם הדוגמאות מ-API.md §3 בלבד.
# הרצה מתוך ai-service/:  uvicorn dev.fake_server:app --port 5001

from fastapi import FastAPI

app = FastAPI(title="fake server (tools only)")

CHECKED_AT = "2026-12-07T20:12:05Z"


@app.get("/tools/schema")
async def schema():
    return {
        "tools": [
            {
                "name": "search_products",
                "description": "Search the store catalog. Returns matching products with real prices and stock, or alternatives when nothing matches.",
                "input_schema": {
                    "type": "object",
                    "properties": {
                        "category": {"type": "string"},
                        "audience": {"type": "string"},
                        "size": {"type": "string"},
                        "color": {"type": "string"},
                        "maxPrice": {"type": "number"},
                        "text": {"type": "string"},
                        "strict": {
                            "type": "array",
                            "items": {"type": "string", "enum": ["size", "price", "color"]},
                        },
                        "limit": {"type": "integer"},
                    },
                },
            },
            {
                "name": "get_product_details",
                "description": "Get full details of one product, including stock per size and color.",
                "input_schema": {
                    "type": "object",
                    "properties": {"productId": {"type": "integer"}},
                    "required": ["productId"],
                },
            },
        ]
    }


@app.get("/tools/facets")
async def facets():
    return {
        "categories": ["נעלי ספורט", "חולצות"],
        "audiences": ["נשים", "גברים", "ילדים"],
        "colors": ["לבן", "שחור", "כחול"],
        "sizes": ["36", "37", "38", "XS", "S", "M"],
    }


@app.post("/tools/search_products")
async def search_products():
    # תמיד אותה התאמה, בלי קשר לקלט
    return {
        "matches": [
            {
                "productId": 12,
                "name": "Cloud Runner",
                "price": 279,
                "category": "נעלי ספורט",
                "audience": "נשים",
                "availableSizes": ["37", "38", "39"],
                "availableColors": ["לבן", "כחול"],
            }
        ],
        "alternatives": [],
        "checkedAt": CHECKED_AT,
    }


@app.post("/tools/get_product_details")
async def get_product_details():
    # תמיד מוצר 12, בלי קשר ל-productId שנשלח
    return {
        "productId": 12,
        "name": "Cloud Runner",
        "price": 279,
        "description": "...",
        "category": "נעלי ספורט",
        "audience": "נשים",
        "variants": [
            {"size": "37", "color": "לבן", "stock": 3},
            {"size": "38", "color": "לבן", "stock": 0},
            {"size": "38", "color": "כחול", "stock": 2},
        ],
        "checkedAt": "2026-12-07T20:12:40Z",
    }
