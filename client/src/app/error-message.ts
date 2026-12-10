// הופך שגיאה מה-server לטקסט בעברית לחלון הצ'אט (SPEC §6).
import { HttpErrorResponse } from '@angular/common/http';

// כשה-server לא שלח הודעה: הוא כבוי, אין רשת, או חסימת CORS (D-111)
export const GENERAL_ERROR_MESSAGE = 'משהו השתבש. נסו שוב בעוד רגע.';

export function errorMessageFor(error: unknown): string {
  // ב-400, ב-429 וב-503 ה-server שולח שדה message עם נוסח קבוע בעברית (D-34, ‏D-73)
  if (error instanceof HttpErrorResponse && typeof error.error?.message === 'string') {
    return error.error.message;
  }
  return GENERAL_ERROR_MESSAGE;
}
