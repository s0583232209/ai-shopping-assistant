// בדיקות ל-ChatPanel עם ChatApi מדומה: שליחה, כרטיסים, שגיאה, המתנה, מגבלות, sessionStorage, ושאלות לדוגמה.
import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, Subject, of, throwError } from 'rxjs';
import { ChatApi } from '../chat-api';
import { ChatMessage, ChatResponse } from '../models';
import {
  ChatPanel,
  EXAMPLE_QUESTIONS,
  MAX_MESSAGE_LENGTH,
  MESSAGES_KEY,
  NARROW_SCREEN_QUERY,
  SESSION_ID_KEY,
} from './chat-panel';

// ChatApi מדומה: הבדיקה קובעת מה send מחזיר, ושומרת עם אילו ערכים הוא נקרא
class FakeChatApi {
  calls: { sessionId: string; message: string }[] = [];
  result: Observable<ChatResponse> = of({ reply: '', products: [] });

  send(sessionId: string, message: string): Observable<ChatResponse> {
    this.calls.push({ sessionId, message });
    return this.result;
  }
}

const REPLY: ChatResponse = {
  reply: 'מצאתי נעל אחת',
  products: [
    {
      productId: 1,
      name: 'נעל ריצה קלה',
      price: 279,
      imageUrl: '',
      availableSizes: ['38'],
      availableColors: ['לבן'],
    },
  ],
};

describe('ChatPanel', () => {
  let api: FakeChatApi;

  beforeEach(async () => {
    sessionStorage.clear();
    api = new FakeChatApi();
    await TestBed.configureTestingModule({
      imports: [ChatPanel],
      providers: [{ provide: ChatApi, useValue: api }],
    }).compileComponents();
  });

  function create() {
    const fixture = TestBed.createComponent(ChatPanel);
    fixture.detectChanges();
    return fixture;
  }

  // מקליד טקסט ושולח את הטופס, כמו משתמש
  function typeAndSend(fixture: ReturnType<typeof create>, text: string): void {
    const element: HTMLElement = fixture.nativeElement;
    const input = element.querySelector('input')!;
    input.value = text;
    input.dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
  }

  it('shows the reply with product cards after sending', () => {
    api.result = of(REPLY);
    const fixture = create();

    typeAndSend(fixture, '  נעלי ריצה  ');

    const element: HTMLElement = fixture.nativeElement;
    expect(api.calls[0].message).toBe('נעלי ריצה'); // אחרי trim
    const bubbles = element.querySelectorAll('app-message-bubble');
    expect(bubbles.length).toBe(2);
    expect(bubbles[0].textContent).toContain('נעלי ריצה');
    expect(bubbles[1].textContent).toContain('מצאתי נעל אחת');
    expect(bubbles[1].querySelectorAll('app-product-card').length).toBe(1);
  });

  it('shows a server error as a system message in the conversation', () => {
    api.result = throwError(
      () =>
        new HttpErrorResponse({
          status: 429,
          error: { error: 'RATE_LIMITED', message: 'נשלחו הרבה הודעות בזמן קצר. נסו שוב בעוד דקה.' },
        }),
    );
    const fixture = create();

    typeAndSend(fixture, 'שלום');

    const system = fixture.nativeElement.querySelector('.system');
    expect(system?.textContent).toContain('נשלחו הרבה הודעות בזמן קצר');
  });

  it('shows the waiting indicator and disables sending while waiting', () => {
    const pending = new Subject<ChatResponse>();
    api.result = pending;
    const fixture = create();
    const element: HTMLElement = fixture.nativeElement;

    typeAndSend(fixture, 'שלום');

    expect(element.querySelector('app-waiting-indicator')).toBeTruthy();
    expect(element.querySelector('input')!.disabled).toBe(true);
    expect(element.querySelector<HTMLButtonElement>('button[type=submit]')!.disabled).toBe(true);

    pending.next(REPLY);
    pending.complete();
    fixture.detectChanges();

    expect(element.querySelector('app-waiting-indicator')).toBeNull();
    expect(element.querySelector('input')!.disabled).toBe(false);
  });

  it('does not send an empty or whitespace-only message', () => {
    const fixture = create();

    typeAndSend(fixture, '   ');

    expect(api.calls.length).toBe(0);
    const button = fixture.nativeElement.querySelector('button[type=submit]') as HTMLButtonElement;
    expect(button.disabled).toBe(true);
  });

  it('limits the input to 500 characters and shows a counter', () => {
    const fixture = create();
    const element: HTMLElement = fixture.nativeElement;
    const input = element.querySelector('input')!;

    expect(input.maxLength).toBe(MAX_MESSAGE_LENGTH);

    input.value = 'שלום';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(element.querySelector('.counter')?.textContent).toBe('4/500');
  });

  it('closes and opens with toggle', () => {
    const fixture = create();
    const element: HTMLElement = fixture.nativeElement;

    element.querySelector<HTMLButtonElement>('.close')!.click();
    fixture.detectChanges();
    expect(element.querySelector('.chat-panel')).toBeNull();

    element.querySelector<HTMLButtonElement>('.open')!.click();
    fixture.detectChanges();
    expect(element.querySelector('.chat-panel')).toBeTruthy();
  });

  it('keeps the session id and messages in sessionStorage across reloads', () => {
    api.result = of(REPLY);
    const first = create();
    typeAndSend(first, 'נעלי ריצה');
    const firstSessionId = api.calls[0].sessionId;

    expect(sessionStorage.getItem(SESSION_ID_KEY)).toBe(firstSessionId);
    const saved: ChatMessage[] = JSON.parse(sessionStorage.getItem(MESSAGES_KEY)!);
    expect(saved.map((m) => m.role)).toEqual(['user', 'assistant']);

    // "רענון": רכיב חדש באותה לשונית מציג את אותה שיחה, ושולח עם אותו מזהה
    first.destroy();
    const second = create();
    expect(second.nativeElement.querySelectorAll('app-message-bubble').length).toBe(2);
    typeAndSend(second, 'יש בכחול?');
    expect(api.calls[1].sessionId).toBe(firstSessionId);
  });

  it('starts with an empty conversation when the saved messages are invalid', () => {
    sessionStorage.setItem(MESSAGES_KEY, 'not json');
    const fixture = create();

    expect(fixture.nativeElement.querySelectorAll('app-message-bubble').length).toBe(0);
  });

  it('shows the example questions with their labels when the conversation is empty', () => {
    const fixture = create();
    const examples = fixture.nativeElement.querySelectorAll('.example') as NodeListOf<HTMLElement>;

    expect(examples.length).toBe(EXAMPLE_QUESTIONS.length);
    expect(examples[0].querySelector('.example-label')?.textContent).toBe(EXAMPLE_QUESTIONS[0].label);
    expect(examples[0].querySelector('.example-question')?.textContent).toBe(EXAMPLE_QUESTIONS[0].question);
  });

  it('sends an example question on click and hides the examples', () => {
    api.result = of(REPLY);
    const fixture = create();
    const element: HTMLElement = fixture.nativeElement;

    element.querySelectorAll<HTMLButtonElement>('.example')[1].click();
    fixture.detectChanges();

    expect(api.calls[0].message).toBe(EXAMPLE_QUESTIONS[1].question);
    expect(element.querySelectorAll('app-message-bubble').length).toBe(2);
    expect(element.querySelector('.example')).toBeNull();
  });

  it('starts closed on a narrow screen, and the backdrop closes it', () => {
    // מדמים טלפון: matchMedia מחזיר התאמה רק לתנאי של המסך הצר
    vi.stubGlobal('matchMedia', (query: string) => ({ matches: query === NARROW_SCREEN_QUERY }));
    try {
      const fixture = create();
      const element: HTMLElement = fixture.nativeElement;
      expect(element.querySelector('.chat-panel')).toBeNull();

      element.querySelector<HTMLButtonElement>('.open')!.click();
      fixture.detectChanges();
      expect(element.querySelector('.chat-panel')).toBeTruthy();

      element.querySelector<HTMLElement>('.backdrop')!.click();
      fixture.detectChanges();
      expect(element.querySelector('.chat-panel')).toBeNull();
    } finally {
      vi.unstubAllGlobals();
    }
  });
});
