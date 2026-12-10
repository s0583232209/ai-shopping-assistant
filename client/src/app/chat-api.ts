// המקום היחיד ששולח הודעות צ'אט ל-server (D-64).
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../environments/environment';
import { ChatResponse } from './models';

@Injectable({ providedIn: 'root' })
export class ChatApi {
  private readonly http = inject(HttpClient);

  send(sessionId: string, message: string): Observable<ChatResponse> {
    // מזהה חדש לכל הודעה, כדי לעקוב אחרי שאלה אחת בכל השכבות (D-47)
    const headers = new HttpHeaders({ 'X-Request-Id': crypto.randomUUID() });

    return this.http.post<ChatResponse>(
      `${environment.apiBaseUrl}/api/chat`,
      { sessionId, message },
      { headers },
    );
  }
}
