// כרטיס מוצר אחד: תמונה, שם, מחיר, מידות וצבעים. רכיב תצוגה בלבד, בלי לוגיקה עסקית.
// אותו רכיב משמש בדף הקטלוג ובתוך תשובות הצ'אט (D-63, ‏D-64).
import { Component, input, signal } from '@angular/core';
import { Product } from '../models';

@Component({
  selector: 'app-product-card',
  templateUrl: './product-card.html',
  styleUrl: './product-card.css',
})
export class ProductCard {
  // הנתונים מגיעים מהרכיב שמציג את הכרטיס. required: אי אפשר להשתמש ברכיב בלי מוצר
  readonly product = input.required<Product>();

  // true כשהדפדפן לא הצליח לטעון את התמונה (למשל קובץ שלא קיים)
  protected readonly imageFailed = signal(false);

  protected onImageError(): void {
    this.imageFailed.set(true);
  }
}
