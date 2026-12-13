// המבנים של הנתונים שמגיעים מה-server (API.md §1), ושל הודעה במסך.

// כרטיס מוצר. נקרא Product כדי שלא יתנגש בשם הרכיב ProductCard (D-64)
export interface Product {
  productId: number;
  name: string;
  price: number;
  imageUrl: string;
  availableSizes: string[];
  availableColors: string[];
}

// התשובה של POST /api/chat
export interface ChatResponse {
  reply: string;
  products: Product[];
}

// הודעה אחת בחלון הצ'אט. 'system' היא הודעת תקלה מ-errorMessageFor.
// products קיים רק בהודעת עוזר שהגיעה עם כרטיסי מוצר.
export interface ChatMessage {
  role: 'user' | 'assistant' | 'system';
  text: string;
  products?: Product[];
}
