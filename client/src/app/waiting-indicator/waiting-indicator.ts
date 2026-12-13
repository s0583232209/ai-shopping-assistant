// אינדיקציית חשיבה: עיגול מסתובב בתוך בועה של העוזר (D-145), וטקסט שמתחלף לפי הזמן,
// בניסוח שתמיד נכון (D-16, ‏D-142).
// הרכיב נוצר מחדש בכל המתנה, ולכן הספירה מתחילה מאפס בכל שליחה.
import { Component, OnDestroy, signal } from '@angular/core';

export const WAITING_TEXTS = {
  start: 'רגע, בודק...',
  after3Seconds: 'עוד רגע...',
  after8Seconds: 'לוקח קצת יותר זמן מהרגיל...',
};

@Component({
  selector: 'app-waiting-indicator',
  // role="status": קורא מסך מקריא את הטקסט כשהוא מתחלף. aria-hidden: העיגול הוא קישוט בלבד.
  // המחלקה spinner מוגדרת ב-styles.css, כי גם הקטלוג משתמש בה
  template: `
    <div class="waiting" role="status">
      <span class="spinner" aria-hidden="true"></span>
      <span>{{ text() }}</span>
    </div>
  `,
  styles: `
    .waiting {
      display: inline-flex;
      align-items: center;
      gap: var(--space-3);
      margin: var(--space-3) 0;
      padding: var(--space-3) var(--space-4);
      border-radius: var(--radius-large);
      border-start-start-radius: var(--radius-small);
      background: var(--color-surface-muted);
      color: var(--color-text-muted);
    }
  `,
})
export class WaitingIndicator implements OnDestroy {
  protected readonly text = signal(WAITING_TEXTS.start);

  // שני טיימרים שמתחילים כשהרכיב נוצר
  private readonly timers = [
    setTimeout(() => this.text.set(WAITING_TEXTS.after3Seconds), 3000),
    setTimeout(() => this.text.set(WAITING_TEXTS.after8Seconds), 8000),
  ];

  // כשהתשובה מגיעה הרכיב נמחק מהמסך. מבטלים את הטיימרים כדי שלא ירוצו אחרי זה
  ngOnDestroy(): void {
    this.timers.forEach((timer) => clearTimeout(timer));
  }
}
