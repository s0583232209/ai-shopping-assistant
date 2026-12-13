// בדיקה מקצה לקצה: כשה-server מחזיר 429, הודעת המערכת מוצגת בתוך השיחה (כרטיס 3.1).
// דורש docker compose שרץ (client ב-4200, ‏server ב-5255).
import { expect, test } from '@playwright/test';

const SERVER_URL = 'http://localhost:5255';
const RATE_LIMITED_TEXT = 'נשלחו הרבה הודעות בזמן קצר. נסו שוב בעוד דקה.';

test('429 from the server is shown as a system message in the chat', async ({ page, request }) => {
  // 1. ממצים את המכסה של הדקה הנוכחית בלי עלות: sessionId לא תקין מקבל 400 בלי קריאה ל-LLM,
  //    אבל נספר בהגבלת הקצב. שולחים עד שמגיע 429, כלומר המכסה נגמרה.
  let status = 0;
  for (let i = 0; i < 60 && status !== 429; i++) {
    const response = await request.post(`${SERVER_URL}/api/chat`, {
      data: { sessionId: 'not-a-uuid', message: 'hi' },
    });
    status = response.status();
  }
  expect(status).toBe(429);

  // 2. שולחים הודעה מהמסך, כמו לקוח
  await page.goto('/');
  await page.getByPlaceholder('כתבו הודעה...').fill('שלום');
  await page.getByRole('button', { name: 'שליחה' }).click();

  // 3. הודעת המערכת מה-server מוצגת בשיחה, ולא נשאר מצב המתנה
  await expect(page.locator('.bubble.system')).toHaveText(RATE_LIMITED_TEXT);
  await expect(page.locator('app-waiting-indicator')).toHaveCount(0);

  // 4. צילום מסך של כל הדף ברגע שהודעת ה-429 מוצגת. fullPage: כל הדף, גם החלק שמחוץ לחלון
  await page.screenshot({ path: 'e2e/screenshots/rate-limit-429.png', fullPage: true });
});
