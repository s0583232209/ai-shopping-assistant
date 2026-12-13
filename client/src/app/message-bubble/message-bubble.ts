// הודעה אחת בצ'אט: הטקסט, ואחריו כרטיסי המוצר שהגיעו איתה. רכיב תצוגה בלבד (D-64).
import { Component, computed, input } from '@angular/core';
import { formatText } from '../format-text';
import { ChatMessage } from '../models';
import { ProductCard } from '../product-card/product-card';

@Component({
  selector: 'app-message-bubble',
  imports: [ProductCard],
  templateUrl: './message-bubble.html',
  styleUrl: './message-bubble.css',
})
export class MessageBubble {
  readonly message = input.required<ChatMessage>();

  // computed: מחושב מחדש רק כשההודעה משתנה. הפירוק למודגש ולרשימות (D-144)
  protected readonly blocks = computed(() => formatText(this.message().text));
}
