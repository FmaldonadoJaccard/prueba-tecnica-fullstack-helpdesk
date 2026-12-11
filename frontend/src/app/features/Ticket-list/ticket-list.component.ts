import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, of, switchMap, tap } from 'rxjs';
import { toErrorMessage } from '../../core/http/error-message';
import {
  PRIORITY_LABELS,
  PagedResult,
  STATUS_LABELS,
  TicketListItem,
  TicketQuery,
} from '../../core/models/ticket.models';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TicketsService } from '../../core/tickets/tickets.service';
import { ReactiveFormsModule } from '@angular/forms';


@Component({
  selector: 'app-ticket-list',
    imports: [DatePipe, ReactiveFormsModule, RouterLink],
  templateUrl: './ticket-list.component.html',
  styleUrl: './ticket-list.component.scss',
})
export class TicketListComponent {
  private readonly ticketsService = inject(TicketsService);
  private readonly reload$ = new Subject<void>();

  protected readonly statusLabels = STATUS_LABELS;
  protected readonly priorityLabels = PRIORITY_LABELS;
  protected readonly pageSizes = [10, 20, 50];

  protected readonly query = signal<TicketQuery>({
    page: 1,
    pageSize: 10,
    sortBy: 'createdAt',
    descending: true,
  });

  protected readonly result = signal<PagedResult<TicketListItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly range = computed(() => {
    const data = this.result();
    if (!data || data.totalCount === 0) {
      return null;
    }
    const from = (data.page - 1) * data.pageSize + 1;
    const to = Math.min(data.page * data.pageSize, data.totalCount);
    return { from, to };
  });

  constructor() {
    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.errorMessage.set(null);
        }),
        switchMap(() =>
          this.ticketsService.search(this.query()).pipe(
            catchError((error: HttpErrorResponse) => {
              this.errorMessage.set(toErrorMessage(error));
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((data) => {
        this.loading.set(false);
        if (data) {
          this.result.set(data);
        }
      });

    this.reload();
  }

  protected reload(): void {
    this.reload$.next();
  }

  protected goToPage(page: number): void {
    this.query.update((q) => ({ ...q, page }));
    this.reload();
  }

  protected changePageSize(value: string): void {
    this.query.update((q) => ({ ...q, pageSize: Number(value), page: 1 }));
    this.reload();
  }
}