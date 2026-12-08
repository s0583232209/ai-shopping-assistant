# נקודת הכניסה של ai-service: יוצר את אפליקציית FastAPI ומחווט את הנתיבים.
# בשלב הזה (כרטיס 1.1) יש רק /health. ‏/chat, הלוגים והאבטחה נוספים בכרטיס 1.7.

import truststore

# משתמשים במאגר התעודות של מערכת ההפעלה בכל חיבור TLS יוצא (D-58).
# חייב לרוץ לפני שנוצר לקוח HTTP כלשהו, ולכן הוא בראש הקובץ.
truststore.inject_into_ssl()

from fastapi import FastAPI  # noqa: E402

app = FastAPI(title="ai-service")


@app.get("/health")
async def health() -> dict[str, str]:
    # ל-ai-service אין מסד, ולכן "חי" פירושו שהתהליך עונה (P-11)
    return {"status": "ok"}
