// טקסט המתנה שמתחלף לפי הזמן שעבר, בניסוח שתמיד נכון (D-16).
// הרכיב נוצר מחדש בכל המתנה, ולכן הספירה מתחילה מאפס בכל שליחה.
import { Component, OnDestroy, signal } from '@angular/core';

export const WAITING_TEXTS = {
  start: 'רגע, בודק...',
  after3Seconds: 'עוד רגע...',
  after8Seconds: 'לוקח קצת יותר זמן מהרגיל...',
};

@Component({
  selector: 'app-waiting-indicator',
  template: `<p class="waiting" role="status">{{ text() }}</p>`,
  styles: `
    .waiting {
      margin: 8px 0;
      color: #666;
      font-style: italic;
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
