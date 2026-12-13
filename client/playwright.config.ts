// הגדרות Playwright לבדיקות מקצה לקצה (D-143): דפדפן אמיתי מול docker compose שכבר רץ.
// הרצה מתוך client/: npm run e2e
import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: './e2e',
  // הבדיקות משתמשות במונה הגבלת הקצב המשותף של ה-server, ולכן רצות אחת אחרי השנייה
  workers: 1,
  use: {
    baseURL: 'http://localhost:4200',
    // Chrome שמותקן במחשב, במקום Chromium ש-Playwright מוריד (ההורדה עלולה להיחסם בנטפרי)
    channel: 'chrome',
    trace: 'retain-on-failure',
  },
});
