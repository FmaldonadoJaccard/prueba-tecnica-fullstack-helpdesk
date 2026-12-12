import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { applyServerErrors } from '../../../core/forms/server-errors';
import { toErrorMessage } from '../../../core/http/error-message';
import { ApiError } from '../../../core/models/api-error';
import { PRIORITY_LABELS, TicketPriority } from '../../../core/models/ticket.models';
import { TicketsService } from '../../../core/tickets/tickets.service';
import { trimmedText } from '../../../core/validation/trimmed-text';

const TITLE = { min: 5, max: 120 };
const DESCRIPTION = { min: 10, max: 2000 };

@Component({
  selector: 'app-ticket-form',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './ticket-form.component.html',
  styleUrl: './ticket-form.component.scss',
})
export class TicketFormComponent {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly ticketsService = inject(TicketsService);

  /** null = modo crear; con valor = modo editar. */
  protected readonly ticketId: number | null = this.readTicketId();
  protected readonly isEdit = this.ticketId !== null;
  protected readonly backLink: (string | number)[] =
    this.ticketId !== null && Number.isInteger(this.ticketId)
      ? ['/tickets', this.ticketId]
      : ['/tickets'];

  protected readonly titleLimits = TITLE;
  protected readonly descriptionLimits = DESCRIPTION;
  protected readonly priorityLabels = PRIORITY_LABELS;
  protected readonly priorities = Object.keys(PRIORITY_LABELS) as TicketPriority[];

  protected readonly form = this.fb.nonNullable.group({
    title: ['', [trimmedText(TITLE.min, TITLE.max)]],
    description: ['', [trimmedText(DESCRIPTION.min, DESCRIPTION.max)]],
    priority: ['Medium' as TicketPriority],
  });

  protected readonly loading = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  constructor() {
    if (this.ticketId !== null) {
      this.loadTicket(this.ticketId);
    }
  }

  protected get title() {
    return this.form.controls.title;
  }

  protected get description() {
    return this.form.controls.description;
  }

  protected submit(): void {
    if (this.saving()) {
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const request = {
      title: value.title.trim(),
      description: value.description.trim(),
      priority: value.priority,
    };

    this.saving.set(true);
    this.errorMessage.set(null);

    const call$ =
      this.ticketId === null
        ? this.ticketsService.create(request)
        : this.ticketsService.update(this.ticketId, request);

    call$.subscribe({
      next: (ticket) => this.router.navigate(['/tickets', ticket.id]),
      error: (error: HttpErrorResponse) => {
        this.saving.set(false);
        this.handleError(error);
      },
    });
  }

  private loadTicket(id: number): void {
    if (!Number.isInteger(id) || id < 1) {
      this.loadError.set('El ticket solicitado no existe.');
      return;
    }

    this.loading.set(true);

    this.ticketsService
      .getById(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ticket) => {
          this.loading.set(false);
          if (ticket.status === 'Closed') {
            this.loadError.set('Este ticket está cerrado y no se puede editar.');
            return;
          }
          this.form.setValue({
            title: ticket.title,
            description: ticket.description,
            priority: ticket.priority,
          });
        },
        error: (error: HttpErrorResponse) => {
          this.loading.set(false);
          this.loadError.set(toErrorMessage(error));
        },
      });
  }

  private readTicketId(): number | null {
    const raw = this.route.snapshot.paramMap.get('id');
    return raw === null ? null : Number(raw);
  }

  private handleError(error: HttpErrorResponse): void {
    const api =
      typeof error.error === 'object' && error.error !== null ? (error.error as ApiError) : null;

    if (error.status === 400 && api?.errors && applyServerErrors(this.form, api.errors)) {
      return;
    }

    this.errorMessage.set(toErrorMessage(error));
  }
}