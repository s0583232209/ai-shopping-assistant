// דף הקטלוג: טוען את כל המוצרים פעם אחת ומציג אותם ברשת של כרטיסים (D-63, ‏D-76).
import { Component, OnInit, inject, signal } from '@angular/core';
import { CatalogApi } from '../catalog-api';
import { errorMessageFor } from '../error-message';
import { Product } from '../models';
import { ProductCard } from '../product-card/product-card';

@Component({
  selector: 'app-catalog-page',
  imports: [ProductCard],
  templateUrl: './catalog-page.html',
  styleUrl: './catalog-page.css',
})
export class CatalogPage implements OnInit {
  private readonly catalogApi = inject(CatalogApi);

  protected readonly products = signal<Product[]>([]);
  protected readonly status = signal<'loading' | 'ready' | 'error'>('loading');
  protected readonly errorText = signal('');

  // Angular קורא ל-ngOnInit פעם אחת, אחרי שהרכיב נוצר
  ngOnInit(): void {
    this.catalogApi.getProducts().subscribe({
      next: (products) => {
        this.products.set(products);
        this.status.set('ready');
      },
      error: (error) => {
        this.errorText.set(errorMessageFor(error));
        this.status.set('error');
      },
    });
  }
}
