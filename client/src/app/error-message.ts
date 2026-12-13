// הופך שגיאה מה-server לטקסט בעברית לחלון הצ'אט ולדף הקטלוג (SPEC §6).
import { HttpErrorResponse } from '@angular/common/http';

// כשה-server לא שלח הודעה: הוא כבוי, אין רשת, או חסימת CORS (D-111)
export const GENERAL_ERROR_MESSAGE = 'משהו השתבש. נסו שוב בעוד רגע.';

export function errorMessageFor(error: unknown): string {
  // ב-400, ב-429 וב-503 ה-server שולח גוף עם error (קוד) ו-message (נוסח קבוע בעברית) (D-34, ‏D-73).
  // status 0 פירושו שלא הגיעה תשובה בכלל. אז error.error הוא שגיאת הדפדפן (למשל TypeError
  // עם message באנגלית "Failed to fetch"), ואסור להציג אותה. לכן בודקים גם status וגם את שני השדות.
  if (
    error instanceof HttpErrorResponse &&
    error.status !== 0 &&
    typeof error.error?.error === 'string' &&
    typeof error.error?.message === 'string'
  ) {
    return error.error.message;
  }
  return GENERAL_ERROR_MESSAGE;
}
