import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Subject, catchError, debounceTime, map, merge, of, switchMap, tap } from 'rxjs';
import { toErrorMessage } from '../../core/http/error-message';
import {
  PRIORITY_LABELS,
  PagedResult,
  STATUS_LABELS,
  TicketListItem,
  TicketQuery,
} from '../../core/models/ticket.models';
import { TicketsService } from '../../core/tickets/tickets.service';
import {
  PAGE_SIZES,
  TICKET_PRIORITIES,
  TICKET_STATUSES,
  isPriority,
  isStatus,
  parseQuery,
  toQueryParams,
} from './ticket-filter';

@Component({
  selector: 'app-ticket-list',
  imports: [DatePipe, ReactiveFormsModule, RouterLink],
  templateUrl: './ticket-list.component.html',
  styleUrl: './ticket-list.component.scss',
})
export class TicketListComponent {
  private readonly ticketsService = inject(TicketsService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly retry$ = new Subject<void>();

  protected readonly statusLabels = STATUS_LABELS;
  protected readonly priorityLabels = PRIORITY_LABELS;
  protected readonly statuses = TICKET_STATUSES;
  protected readonly priorities = TICKET_PRIORITIES;
  protected readonly pageSizes = PAGE_SIZES;

  /** La consulta sale de la URL: es la única fuente de verdad. */
  protected readonly query = toSignal(this.route.queryParamMap.pipe(map(parseQuery)), {
    initialValue: parseQuery(this.route.snapshot.queryParamMap),
  });

  protected readonly searchControl = new FormControl('', { nonNullable: true });

  protected readonly result = signal<PagedResult<TicketListItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly hasFilters = computed(() => {
    const q = this.query();
    return !!(q.status || q.priority || q.q);
  });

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
    // 1) Cada cambio de URL (o un "Reintentar") dispara una consulta.
    //    switchMap cancela la anterior si llega otra antes de terminar.
    merge(
      toObservable(this.query),
      this.retry$.pipe(map(() => this.query())),
    )
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.errorMessage.set(null);
        }),
        switchMap((q) =>
          this.ticketsService.search(q).pipe(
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

    // 2) El buscador espera 350 ms sin teclear y recién ahí cambia la URL.
    this.searchControl.valueChanges
      .pipe(debounceTime(350), takeUntilDestroyed())
      .subscribe((text) => {
        const search = text.trim() || undefined;
        if (search !== this.query().q) {
          this.navigate({ q: search, page: 1 });
        }
      });

    // 3) Si la URL cambia desde afuera (atrás, enlace, "Limpiar"), el campo la sigue.
    //    emitEvent: false evita que eso dispare otra búsqueda.
    effect(() => {
      const fromUrl = this.query().q ?? '';
      if (fromUrl !== this.searchControl.value.trim()) {
        this.searchControl.setValue(fromUrl, { emitEvent: false });
      }
    });
  }

  protected reload(): void {
    this.retry$.next();
  }

  protected changeStatus(value: string): void {
    this.navigate({ status: isStatus(value) ? value : undefined, page: 1 });
  }

  protected changePriority(value: string): void {
    this.navigate({ priority: isPriority(value) ? value : undefined, page: 1 });
  }

  protected changeOrder(value: string): void {
    this.navigate({ descending: value !== 'asc', page: 1 });
  }

  protected goToPage(page: number): void {
    this.navigate({ page });
  }

  protected changePageSize(value: string): void {
    this.navigate({ pageSize: Number(value), page: 1 });
  }

  protected clearFilters(): void {
    this.navigate({ status: undefined, priority: undefined, q: undefined, page: 1 });
  }

  /** Cambiar un filtro = navegar a una URL nueva; el resto sale solo. */
  private navigate(changes: Partial<TicketQuery>): void {
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toQueryParams({ ...this.query(), ...changes }),
    });
  }
}