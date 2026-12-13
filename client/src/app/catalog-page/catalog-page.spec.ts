// בדיקות ל-CatalogPage עם HttpClient מדומה: טעינה, רשת כרטיסים, ושגיאה.
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { environment } from '../../environments/environment';
import { Product } from '../models';
import { CatalogPage } from './catalog-page';

const PRODUCTS: Product[] = [
  { productId: 1, name: 'א', price: 100, imageUrl: '', availableSizes: ['S'], availableColors: ['לבן'] },
  { productId: 2, name: 'ב', price: 200, imageUrl: '', availableSizes: ['M'], availableColors: ['שחור'] },
];

describe('CatalogPage', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CatalogPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    // HttpTestingController: תופס את הבקשות, והבדיקה קובעת מה חוזר
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify()); // אין בקשות שלא טופלו

  it('shows loading, then a card for each product', () => {
    const fixture = TestBed.createComponent(CatalogPage);
    fixture.detectChanges(); // מפעיל את ngOnInit
    const element: HTMLElement = fixture.nativeElement;
    expect(element.textContent).toContain('טוען מוצרים...');

    http.expectOne(`${environment.apiBaseUrl}/api/products`).flush(PRODUCTS);
    fixture.detectChanges();

    expect(element.querySelectorAll('app-product-card').length).toBe(2);
  });

  it('shows an error message when loading fails', () => {
    const fixture = TestBed.createComponent(CatalogPage);
    fixture.detectChanges();

    http
      .expectOne(`${environment.apiBaseUrl}/api/products`)
      .flush(null, { status: 0, statusText: 'Unknown Error' });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.error')?.textContent).toContain('משהו השתבש');
  });
});
