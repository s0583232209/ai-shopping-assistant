// חלון צ'אט מינימלי לכרטיס 1.7ב (D-107): הודעות, שדה טקסט וכפתור שליחה.
// ה-ChatPanel המלא (צד שמאל, פתיחה וסגירה, כרטיסים, טקסט המתנה) ייבנה בכרטיסים הבאים.
import { Component, inject, signal } from '@angular/core';
import { ChatApi } from '../chat-api';
import { errorMessageFor } from '../error-message';
import { ChatMessage } from '../models';

@Component({
  selector: 'app-chat-panel',
  templateUrl: './chat-panel.html',
  styleUrl: './chat-panel.css',
})
export class ChatPanel {
  private readonly chatApi = inject(ChatApi);

  // מזהה אחד לכל טעינה של הדף, בזיכרון בלבד, עד שתתקבל החלטה ב-P-09 (D-107)
  private readonly sessionId = crypto.randomUUID();

  protected readonly messages = signal<ChatMessage[]>([]);
  protected readonly draft = signal('');
  protected readonly isWaiting = signal(false);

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

    this.addMessage('user', text);
    this.draft.set('');
    this.isWaiting.set(true);

    this.chatApi.send(this.sessionId, text).subscribe({
      next: (response) => {
        this.addMessage('assistant', response.reply);
        this.isWaiting.set(false);
      },
      error: (error) => {
        this.addMessage('system', errorMessageFor(error));
        this.isWaiting.set(false);
      },
    });
  }

  private addMessage(role: ChatMessage['role'], text: string): void {
    // מערך חדש, כדי ש-Angular יזהה שהרשימה השתנתה
    this.messages.update((list) => [...list, { role, text }]);
  }
}
