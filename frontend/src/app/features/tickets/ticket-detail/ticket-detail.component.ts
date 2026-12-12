import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Observable, Subject, catchError, map, merge, of, switchMap, tap } from 'rxjs';
import { toErrorMessage } from '../../../core/http/error-message';
import {
  PRIORITY_LABELS,
  STATUS_LABELS,
  TicketDetail,
  TicketStatus,
} from '../../../core/models/ticket.models';
import { TicketsService } from '../../../core/tickets/tickets.service';

import { TicketCommentsComponent } from '../ticket-comment/ticket-comments.component';
interface LoadError {
  notFound: boolean;
  message: string;
}

@Component({
  selector: 'app-ticket-detail',
  imports: [DatePipe, RouterLink,TicketCommentsComponent],
  templateUrl: './ticket-detail.component.html',
  styleUrl: './ticket-detail.component.scss',
})
export class TicketDetailComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly ticketsService = inject(TicketsService);
  private readonly retry$ = new Subject<void>();
  private currentId = 0;

  protected readonly statusLabels = STATUS_LABELS;
  protected readonly priorityLabels = PRIORITY_LABELS;

  protected readonly ticket = signal<TicketDetail | null>(null);
  protected readonly loadError = signal<LoadError | null>(null);
  protected readonly changing = signal(false);
  protected readonly confirmClose = signal(false);
  protected readonly actionError = signal<string | null>(null);

  constructor() {
    const fromRoute$ = this.route.paramMap.pipe(
      map((params) => Number(params.get('id'))),
      tap((id) => {
        this.currentId = id;
        this.ticket.set(null);
        this.confirmClose.set(false);
        this.actionError.set(null);
      }),
    );

    merge(fromRoute$, this.retry$.pipe(map(() => this.currentId)))
      .pipe(
        tap(() => this.loadError.set(null)),
        switchMap((id) => this.fetch(id)),
        takeUntilDestroyed(),
      )
      .subscribe((ticket) => {
        if (ticket) {
          this.ticket.set(ticket);
        }
      });
  }

  protected reload(): void {
    this.retry$.next();
  }

  protected requestStatus(status: TicketStatus): void {
    if (status === 'Closed') {
      this.confirmClose.set(true);
      return;
    }
    this.applyStatus(status);
  }

  protected cancelClose(): void {
    this.confirmClose.set(false);
  }

  protected applyStatus(status: TicketStatus): void {
    const current = this.ticket();
    if (!current || this.changing()) {
      return;
    }

    this.changing.set(true);
    this.actionError.set(null);

    this.ticketsService.changeStatus(current.id, status).subscribe({
      next: (updated) => {
        this.ticket.set(updated);
        this.confirmClose.set(false);
        this.changing.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.changing.set(false);
        this.confirmClose.set(false);
        this.actionError.set(toErrorMessage(error));
        if (error.status === 409) {
          // Alguien más cambió el ticket: se recarga para mostrar sus estados reales.
          this.reload();
        }
      },
    });
  }

  private fetch(id: number): Observable<TicketDetail | null> {
    if (!Number.isInteger(id) || id < 1) {
      this.loadError.set({ notFound: true, message: 'El ticket solicitado no existe.' });
      return of(null);
    }

    return this.ticketsService.getById(id).pipe(
      catchError((error: HttpErrorResponse) => {
        this.loadError.set({ notFound: error.status === 404, message: toErrorMessage(error) });
        return of(null);
      }),
    );
  }
}