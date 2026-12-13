// בדיקות ל-WaitingIndicator: הטקסט מתחלף אחרי 3 ו-8 שניות, והטיימרים מתבטלים במחיקה.
import { TestBed } from '@angular/core/testing';
import { WAITING_TEXTS, WaitingIndicator } from './waiting-indicator';

describe('WaitingIndicator', () => {
  // שעון מדומה: הבדיקה מקדמת את הזמן בעצמה, בלי לחכות באמת
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  function textOf(fixture: { nativeElement: HTMLElement; detectChanges(): void }): string {
    fixture.detectChanges();
    return fixture.nativeElement.textContent?.trim() ?? '';
  }

  it('changes the text by elapsed time', () => {
    const fixture = TestBed.createComponent(WaitingIndicator);
    expect(textOf(fixture)).toBe(WAITING_TEXTS.start);

    vi.advanceTimersByTime(2999);
    expect(textOf(fixture)).toBe(WAITING_TEXTS.start);

    vi.advanceTimersByTime(1);
    expect(textOf(fixture)).toBe(WAITING_TEXTS.after3Seconds);

    vi.advanceTimersByTime(5000);
    expect(textOf(fixture)).toBe(WAITING_TEXTS.after8Seconds);
  });

  it('clears its timers when destroyed', () => {
    const fixture = TestBed.createComponent(WaitingIndicator);
    fixture.detectChanges();
    // ל-Angular יש טיימרים משלו, ולכן בודקים שבדיוק שני הטיימרים של הרכיב נעלמו
    const before = vi.getTimerCount();

    fixture.destroy();

    expect(vi.getTimerCount()).toBe(before - 2);
  });
});
