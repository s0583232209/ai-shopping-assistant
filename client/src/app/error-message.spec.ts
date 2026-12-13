// בדיקות ל-errorMessageFor: ההודעה מה-server כשיש, וההודעה הכללית כשאין.
import { HttpErrorResponse } from '@angular/common/http';
import { GENERAL_ERROR_MESSAGE, errorMessageFor } from './error-message';

describe('errorMessageFor', () => {
  it('returns the server message on 503', () => {
    const error = new HttpErrorResponse({
      status: 503,
      error: { error: 'AI_UNAVAILABLE', message: 'העוזר לא זמין כרגע. נסו שוב בעוד רגע.' },
    });
    expect(errorMessageFor(error)).toBe('העוזר לא זמין כרגע. נסו שוב בעוד רגע.');
  });

  it('returns the server message on 400', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { error: 'INVALID_REQUEST', message: 'הבקשה לא תקינה.' },
    });
    expect(errorMessageFor(error)).toBe('הבקשה לא תקינה.');
  });

  it('returns the general message when the server is unreachable', () => {
    // status 0 = no answer at all (server down, network, CORS)
    const error = new HttpErrorResponse({ status: 0, error: null });
    expect(errorMessageFor(error)).toBe(GENERAL_ERROR_MESSAGE);
  });

  it('returns the general message when fetch fails (server down)', () => {
    // כך זה נראה באמת עם withFetch: הדפדפן זורק TypeError עם הודעה באנגלית
    const error = new HttpErrorResponse({ status: 0, error: new TypeError('Failed to fetch') });
    expect(errorMessageFor(error)).toBe(GENERAL_ERROR_MESSAGE);
  });

  it('returns the general message when the body is not our error contract', () => {
    // למשל דף שגיאה של שרת ביניים, בלי השדה error
    const error = new HttpErrorResponse({ status: 502, error: { message: 'Bad Gateway' } });
    expect(errorMessageFor(error)).toBe(GENERAL_ERROR_MESSAGE);
  });

  it('returns the general message for an error that is not from HTTP', () => {
    expect(errorMessageFor(new Error('boom'))).toBe(GENERAL_ERROR_MESSAGE);
  });
});
