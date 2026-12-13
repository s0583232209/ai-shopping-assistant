// מפרק את תשובת העוזר לשורות ולקטעים, כדי להציג מודגש ורשימות בלי innerHTML (D-144).
// התוצאה היא נתונים בלבד. התבנית של MessageBubble בונה מהם את ה-HTML, וכל קטע מוצג כטקסט.

// קטע בתוך שורה: טקסט רגיל או מודגש
export interface TextSegment {
  text: string;
  bold: boolean;
}

// שורה אחת: 'paragraph' היא שורה רגילה, ו-'bullet' היא שורה שהתחילה ב-"- "
export interface TextLine {
  kind: 'paragraph' | 'bullet';
  segments: TextSegment[];
}

// קבוצה של שורות רצופות מאותו סוג. שורות רשימה רצופות נכנסות ל-<ul> אחד
export interface TextBlock {
  kind: 'paragraph' | 'list';
  lines: TextLine[];
}

const BULLET_PREFIX = '- ';

export function formatText(text: string): TextBlock[] {
  const blocks: TextBlock[] = [];

  for (const rawLine of text.split('\n')) {
    const line = rawLine.trim();
    // שורה ריקה מפרידה בין פסקאות. היא סוגרת את הבלוק הנוכחי ולא מוצגת
    if (line === '') {
      blocks.push({ kind: 'paragraph', lines: [] });
      continue;
    }

    const isBullet = line.startsWith(BULLET_PREFIX);
    const content = isBullet ? line.slice(BULLET_PREFIX.length) : line;
    const textLine: TextLine = { kind: isBullet ? 'bullet' : 'paragraph', segments: splitBold(content) };
    const blockKind = isBullet ? 'list' : 'paragraph';

    // ממשיכים את הבלוק האחרון אם הוא מאותו סוג, אחרת פותחים בלוק חדש
    const last = blocks.at(-1);
    if (last && last.kind === blockKind && last.lines.length > 0) {
      last.lines.push(textLine);
    } else {
      blocks.push({ kind: blockKind, lines: [textLine] });
    }
  }

  // הבלוקים הריקים שימשו רק כמפרידים
  return blocks.filter((block) => block.lines.length > 0);
}

// מפצל שורה לפי **. החלקים במקומות האי-זוגיים (1, 3, ...) היו בין זוג של **.
// אם מספר ה-** אי-זוגי, ה-** האחרון לא נסגר, ולכן מחזירים אותו לטקסט כמו שהוא.
function splitBold(line: string): TextSegment[] {
  const parts = line.split('**');
  const hasUnclosed = parts.length % 2 === 0;
  if (hasUnclosed) {
    const lastTwo = parts.splice(-2, 2);
    parts.push(lastTwo.join('**'));
  }

  return parts
    .map((part, index) => ({ text: part, bold: index % 2 === 1 }))
    .filter((segment) => segment.text !== '');
}
