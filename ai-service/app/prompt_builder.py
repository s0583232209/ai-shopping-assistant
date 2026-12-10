# בניית פרומפט המערכת (system) שנשלח ל-Claude בכל סבב (D-09, SPEC §5.4).
# החלק הקבוע ראשון, והערכים החוקיים מה-server בסוף. הנוסח הוא טיוטה (P-15), שתכויל מול סט ההערכה בכרטיס 2.5.

# הכללים הקבועים, באנגלית: המודל עוקב אחריהם בצורה מדויקת יותר, והוא עונה ללקוח בעברית.
# הם לא תלויים בבקשה, ולכן זהים בכל קריאה.
FIXED_RULES = """You are the shopping assistant of an online fashion store. Always answer in Hebrew.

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
  help with finding items in the store."""


def build_system(facets: dict) -> str:
    """מחזיר את פרומפט המערכת: הכללים הקבועים, ואחריהם רשימות הערכים החוקיים.

    facets הוא התשובה של GET /tools/facets, שנשלפת בכל בקשה, כי הערכים תלויים במלאי (D-09).
    """
    # גישה ישירה עם []: אם ה-server יחזיר מבנה אחר, נקבל שגיאה ברורה, ולא פרומפט עם רשימה ריקה
    valid_values = "\n".join(
        [
            "Valid values:",
            "categories: " + ", ".join(facets["categories"]),
            "audiences: " + ", ".join(facets["audiences"]),
            "colors: " + ", ".join(facets["colors"]),
            "sizes: " + ", ".join(facets["sizes"]),
        ]
    )
    return FIXED_RULES + "\n\n" + valid_values
