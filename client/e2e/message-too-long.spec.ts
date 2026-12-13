// בדיקה מקצה לקצה: הודעה ארוכה מ-500 תווים (כרטיס 3.1, ‏D-140).
// השדה מגביל ל-500, וגם כשעוקפים אותו ה-server מחזיר 400 שמוצג כהודעת מערכת. בלי עלות: ה-server
// דוחה את ההודעה לפני ai-service. דורש docker compose שרץ.
import { expect, test } from '@playwright/test';

const MESSAGE_TOO_LONG_TEXT = 'ההודעה ארוכה מדי (עד 500 תווים).';

test('a message over 500 characters is blocked in the UI and rejected by the server', async ({
  page,
}) => {
  await page.goto('/');
  // מחכים שהקטלוג והתמונות ייטענו, כדי שצילום המסך יכלול את כל הדף
  await page.waitForLoadState('networkidle');
  const input = page.getByPlaceholder('כתבו הודעה...');

  // 1. השדה עצמו: מקלידים 600 תווים, ונשארים 500
  await input.fill('א'.repeat(600));
  await expect(input).toHaveValue('א'.repeat(500));
  await expect(page.locator('.counter')).toHaveText('500/500');
  await page.screenshot({ path: 'e2e/screenshots/message-too-long-ui.png', fullPage: true });

  // 2. עוקפים את השדה, כמו מי שמוחק את maxlength בכלי הפיתוח, ושולחים 501 תווים
  await input.evaluate((element: HTMLInputElement) => element.removeAttribute('maxlength'));
  await input.fill('א'.repeat(501));
  await page.getByRole('button', { name: 'שליחה' }).click();

  // ה-server הוא שאוכף את המגבלה (D-01), וה-client מציג את הנוסח שלו
  await expect(page.locator('.bubble.system')).toHaveText(MESSAGE_TOO_LONG_TEXT);
  await page.screenshot({ path: 'e2e/screenshots/message-too-long-server.png', fullPage: true });
});
