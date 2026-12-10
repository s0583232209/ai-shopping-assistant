// המעטפת של האפליקציה. בכרטיס הזה היא מציגה רק את חלון הצ'אט (D-107).
import { Component } from '@angular/core';
import { ChatPanel } from './chat-panel/chat-panel';

@Component({
  selector: 'app-root',
  imports: [ChatPanel],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {}
