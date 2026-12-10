// הגדרות כלליות של האפליקציה: השירותים שזמינים לכל חלק בה.
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withFetch } from '@angular/common/http';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // HttpClient לבקשות ל-server, מעל fetch של הדפדפן
    provideHttpClient(withFetch()),
  ],
};
