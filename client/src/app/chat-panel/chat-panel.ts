// חלון הצ'אט בצד שמאל של המסך (D-63, ‏D-64): נפתח ונסגר, שולח הודעות ומציג תשובות עם כרטיסים.
// המזהה של השיחה וההודעות שעל המסך נשמרים ב-sessionStorage של הלשונית (D-141).
import { Component, inject, signal } from '@angular/core';
import { ChatApi } from '../chat-api';
import { errorMessageFor } from '../error-message';
import { MessageBubble } from '../message-bubble/message-bubble';
import { ChatMessage } from '../models';
import { WaitingIndicator } from '../waiting-indicator/waiting-indicator';

// המפתחות ב-sessionStorage. הוא נמחק כשהלשונית נסגרת, ולכל לשונית יש עותק משלה
export const SESSION_ID_KEY = 'chat.sessionId';
export const MESSAGES_KEY = 'chat.messages';

// אותה מגבלה כמו ב-server (MESSAGE_TOO_LONG). ה-server בודק בכל מקרה, כאן זו רק נוחות ללקוח
export const MAX_MESSAGE_LENGTH = 500;

@Component({
  selector: 'app-chat-panel',
  imports: [MessageBubble, WaitingIndicator],
  templateUrl: './chat-panel.html',
  styleUrl: './chat-panel.css',
})
export class ChatPanel {
  private readonly chatApi = inject(ChatApi);

  private readonly sessionId = loadSessionId();

  protected readonly maxLength = MAX_MESSAGE_LENGTH;
  protected readonly isOpen = signal(true);
  protected readonly messages = signal<ChatMessage[]>(loadMessages());
  protected readonly draft = signal('');
  protected readonly isWaiting = signal(false);

  protected toggle(): void {
    this.isOpen.update((open) => !open);
  }

  protected onInput(event: Event): void {
    this.draft.set((event.target as HTMLInputElement).value);
  }

  protected onSubmit(event: Event): void {
    event.preventDefault(); // שליחה של טופס HTML טוענת את הדף מחדש. כאן מונעים את זה
    this.send();
  }

  private send(): void {
    const text = this.draft().trim();
    if (text === '' || this.isWaiting()) {
      return;
    }

    this.addMessage({ role: 'user', text });
    this.draft.set('');
    this.isWaiting.set(true);

    this.chatApi.send(this.sessionId, text).subscribe({
      next: (response) => {
        this.addMessage({ role: 'assistant', text: response.reply, products: response.products });
        this.isWaiting.set(false);
      },
      error: (error) => {
        this.addMessage({ role: 'system', text: errorMessageFor(error) });
        this.isWaiting.set(false);
      },
    });
  }

  private addMessage(message: ChatMessage): void {
    // מערך חדש, כדי ש-Angular יזהה שהרשימה השתנתה
    this.messages.update((list) => [...list, message]);
    // שמירה אחרי כל הודעה, כדי שרענון של הדף יציג את אותה שיחה
    sessionStorage.setItem(MESSAGES_KEY, JSON.stringify(this.messages()));
  }
}

// המזהה שכבר נשמר בלשונית, או מזהה חדש בפעם הראשונה
function loadSessionId(): string {
  let id = sessionStorage.getItem(SESSION_ID_KEY);
  if (id === null) {
    id = crypto.randomUUID();
    sessionStorage.setItem(SESSION_ID_KEY, id);
  }
  return id;
}

// ההודעות שנשמרו בלשונית. אם אין, או שהערך לא תקין, מתחילים מרשימה ריקה
function loadMessages(): ChatMessage[] {
  const saved = sessionStorage.getItem(MESSAGES_KEY);
  if (saved === null) {
    return [];
  }
  try {
    const parsed = JSON.parse(saved);
    return Array.isArray(parsed) ? parsed : [];
  } catch {
    return [];
  }
}
