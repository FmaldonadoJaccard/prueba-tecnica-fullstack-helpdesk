import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreateCommentRequest, TicketComment } from '../models/ticket.models';

@Injectable({ providedIn: 'root' })
export class CommentsService {
  private readonly http = inject(HttpClient);

  list(ticketId: number): Observable<TicketComment[]> {
    return this.http.get<TicketComment[]>(this.url(ticketId));
  }

  create(ticketId: number, request: CreateCommentRequest): Observable<TicketComment> {
    return this.http.post<TicketComment>(this.url(ticketId), request);
  }

  private url(ticketId: number): string {
    return `${environment.apiUrl}/tickets/${ticketId}/comments`;
  }
}