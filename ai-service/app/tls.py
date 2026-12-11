# הקשר ה-TLS לכל החיבורים היוצאים של ai-service: ל-Claude ול-server (D-58, D-124).
# מקום אחד שקובע איך בודקים תעודות, במקום ברירת המחדל של כל ספרייה.

import ssl

import truststore


def create_ssl_context() -> ssl.SSLContext:
    """הקשר TLS שבודק תעודות לפי מאגר התעודות של מערכת ההפעלה, בלי הבדיקה הקפדנית של Python 3.13+."""
    # truststore: מאגר התעודות של מערכת ההפעלה, שבו מותקנת תעודת נטפרי (D-58).
    # PROTOCOL_TLS_CLIENT מפעיל את שתי הבדיקות החשובות: שרשרת תעודות תקפה (CERT_REQUIRED),
    # ושם השרת תואם לתעודה (check_hostname). אף אחת מהן לא מכובה כאן.
    context = truststore.SSLContext(ssl.PROTOCOL_TLS_CLIENT)

    # VERIFY_X509_STRICT מוסיף בדיקות תאימות ל-RFC 5280 על כל תעודה בשרשרת.
    # תעודת השורש הישנה של נטפרי, שהשרת שלהם מציג ראשונה, לא כוללת את ההרחבה keyUsage, ולכן
    # בקונטיינר (Linux) החיבור ל-Claude נכשל. ב-Windows הבדיקה נעשית במערכת ההפעלה ולא מושפעת.
    # הדגל לא מופעל ב-SSLContext שנוצר ישירות, אבל מוסר כאן במפורש כדי שההחלטה תהיה גלויה (D-124).
    context.verify_flags &= ~ssl.VERIFY_X509_STRICT
    return context
