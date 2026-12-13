// המעטפת של האפליקציה: כותרת, דף הקטלוג, וחלון הצ'אט מעליו (D-63, ‏D-64). בלי לוגיקה.
import { Component } from '@angular/core';
import { CatalogPage } from './catalog-page/catalog-page';
import { ChatPanel } from './chat-panel/chat-panel';

@Component({
  selector: 'app-root',
  imports: [CatalogPage, ChatPanel],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {}
