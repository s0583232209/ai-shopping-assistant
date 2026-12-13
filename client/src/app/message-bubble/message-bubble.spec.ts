// בדיקות ל-MessageBubble: מודגש ורשימה מוצגים כ-HTML שהתבנית בנתה, ותוכן מהשרת נשאר טקסט (D-144).
import { TestBed } from '@angular/core/testing';
import { ChatMessage } from '../models';
import { MessageBubble } from './message-bubble';

describe('MessageBubble', () => {
  function render(message: ChatMessage): HTMLElement {
    const fixture = TestBed.createComponent(MessageBubble);
    // setInput: מעביר ערך ל-input של הרכיב, כמו [message]="..." בתבנית
    fixture.componentRef.setInput('message', message);
    fixture.detectChanges();
    return fixture.nativeElement;
  }

  it('shows **bold** as <strong> without the asterisks', () => {
    const element = render({ role: 'assistant', text: 'יש לנו **נעל ריצה קלה** במלאי' });

    expect(element.querySelector('strong')?.textContent).toBe('נעל ריצה קלה');
    expect(element.textContent).not.toContain('**');
  });

  it('shows "- " lines as a list', () => {
    const element = render({ role: 'assistant', text: 'האפשרויות:\n- נעל א\n- נעל ב' });

    const items = element.querySelectorAll('ul li');
    expect(items.length).toBe(2);
    expect(items[0].textContent?.trim()).toBe('נעל א');
    expect(element.querySelector('p')?.textContent?.trim()).toBe('האפשרויות:');
  });

  it('keeps HTML from the server as text', () => {
    const element = render({ role: 'assistant', text: '**<img src=x onerror=alert(1)>**' });

    expect(element.querySelector('img')).toBeNull();
    expect(element.querySelector('strong')?.textContent).toBe('<img src=x onerror=alert(1)>');
  });

  it('uses the role as the bubble class', () => {
    const element = render({ role: 'user', text: 'שלום' });

    expect(element.querySelector('.bubble.user')).toBeTruthy();
  });
});
