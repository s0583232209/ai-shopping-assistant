# בניית האימג' של ai-service: ‏Python 3.14 (D-28), התלויות של זמן ריצה בלבד, והרצה ב-uvicorn.
FROM python:3.14-slim

WORKDIR /app

# תעודת נטפרי (O-11): בבנייה מקומית docker compose מעביר אותה כ-secret, והיא מתווספת
# למאגר התעודות של הקונטיינר. בבנייה בענן אין secret, והשלב לא עושה כלום.
# בדיקת התעודות לא מכובה בשום מצב. רק מוסיפים תעודת שורש מוכרת.
RUN --mount=type=secret,id=netfree_ca,required=false \
    if [ -s /run/secrets/netfree_ca ]; then \
        cp /run/secrets/netfree_ca /usr/local/share/ca-certificates/netfree-ca.crt \
        && update-ca-certificates; \
    fi

# קודם רק requirements.txt, כדי ששכבת ההתקנה תישמר במטמון כשמשנים רק קוד
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

COPY app ./app

EXPOSE 8000
CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8000"]
