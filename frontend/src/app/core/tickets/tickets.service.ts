import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ChangeStatusRequest,
  CreateTicketRequest,
  PagedResult,
  TicketDetail,
  TicketListItem,
  TicketQuery,
  TicketStatus,
  UpdateTicketRequest,
} from '../models/ticket.models';


@Injectable({ providedIn: 'root' })
export class TicketsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/tickets`;

  search(query: TicketQuery): Observable<PagedResult<TicketListItem>> {
    let params = new HttpParams()
      .set('page', query.page)
      .set('pageSize', query.pageSize)
      .set('sortBy', query.sortBy)
      .set('descending', query.descending);
      

    if (query.status) {
      params = params.set('status', query.status);
    }
    if (query.priority) {
      params = params.set('priority', query.priority);
    }
    if (query.q) {
      params = params.set('q', query.q);
    }

    return this.http.get<PagedResult<TicketListItem>>(this.baseUrl, { params });
  }
  create(request: CreateTicketRequest): Observable<TicketDetail> {
    return this.http.post<TicketDetail>(this.baseUrl, request);
  }
    getById(id: number): Observable<TicketDetail> {
    return this.http.get<TicketDetail>(`${this.baseUrl}/${id}`);
  }

  update(id: number, request: UpdateTicketRequest): Observable<TicketDetail> {
    return this.http.put<TicketDetail>(`${this.baseUrl}/${id}`, request);
  }

  changeStatus(id: number, status: TicketStatus): Observable<TicketDetail> {
    const body: ChangeStatusRequest = { status };
    return this.http.patch<TicketDetail>(`${this.baseUrl}/${id}/status`, body);
  }
}