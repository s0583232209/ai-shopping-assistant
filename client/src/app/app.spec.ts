// בדיקת עשן: המעטפת של האפליקציה נוצרת, עם הכותרת, הקטלוג והצ'אט.
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    sessionStorage.clear();
    await TestBed.configureTestingModule({
      imports: [App],
      // HttpClient מדומה: CatalogPage שולח בקשה בעלייה, ואף בקשה לא יוצאת לרשת
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
  });

  it('should create the app with catalog and chat', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector('h1')?.textContent).toContain('חנות אופנה');
    expect(element.querySelector('app-catalog-page')).toBeTruthy();
    expect(element.querySelector('app-chat-panel')).toBeTruthy();
  });
});
