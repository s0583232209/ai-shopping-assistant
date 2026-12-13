// בדיקות ל-ProductCard: הצגת הפרטים, placeholder לתמונה חסרה, ומוצר שאזל.
import { TestBed } from '@angular/core/testing';
import { Product } from '../models';
import { ProductCard } from './product-card';

const PRODUCT: Product = {
  productId: 1,
  name: 'נעל ריצה קלה',
  price: 279,
  imageUrl: 'assets/products/light-running-shoe.jpg',
  availableSizes: ['37', '38'],
  availableColors: ['לבן', 'ורוד'],
};

function render(product: Product) {
  const fixture = TestBed.createComponent(ProductCard);
  // setInput: הדרך לתת ערך ל-input() בבדיקה
  fixture.componentRef.setInput('product', product);
  fixture.detectChanges();
  return fixture;
}

describe('ProductCard', () => {
  it('shows name, price, sizes, colors and image', () => {
    const element: HTMLElement = render(PRODUCT).nativeElement;

    expect(element.querySelector('.name')?.textContent).toBe('נעל ריצה קלה');
    expect(element.querySelector('.price')?.textContent).toBe('279 ₪');
    expect(element.textContent).toContain('מידות: 37, 38');
    expect(element.textContent).toContain('צבעים: לבן, ורוד');
    expect(element.querySelector('img')?.getAttribute('src')).toBe(PRODUCT.imageUrl);
  });

  it('shows a placeholder when imageUrl is empty', () => {
    const element: HTMLElement = render({ ...PRODUCT, imageUrl: '' }).nativeElement;

    expect(element.querySelector('img')).toBeNull();
    expect(element.querySelector('.image-placeholder')).toBeTruthy();
  });

  it('shows a placeholder when the image fails to load', () => {
    const fixture = render(PRODUCT);
    const element: HTMLElement = fixture.nativeElement;

    element.querySelector('img')!.dispatchEvent(new Event('error'));
    fixture.detectChanges();

    expect(element.querySelector('img')).toBeNull();
    expect(element.querySelector('.image-placeholder')).toBeTruthy();
  });

  it('shows "out of stock" when there are no sizes in stock', () => {
    const element: HTMLElement = render({
      ...PRODUCT,
      availableSizes: [],
      availableColors: [],
    }).nativeElement;

    expect(element.querySelector('.out-of-stock')?.textContent).toBe('אזל מהמלאי');
    expect(element.textContent).not.toContain('מידות:');
  });

  it('shows server text as text, not as HTML', () => {
    const element: HTMLElement = render({ ...PRODUCT, name: '<b>bold</b>' }).nativeElement;

    expect(element.querySelector('.name')?.textContent).toBe('<b>bold</b>');
    expect(element.querySelector('b')).toBeNull();
  });
});
