import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Subject, catchError, map, merge, of, switchMap, tap } from 'rxjs';
import { applyServerErrors } from '../../../core/forms/server-errors';
import { toErrorMessage } from '../../../core/http/error-message';
import { ApiError } from '../../../core/models/api-error';
import { TicketComment } from '../../../core/models/ticket.models';
import { CommentsService } from '../../../core/tickets/comments.service';
import { trimmedText } from '../../../core/validation/trimmed-text';

const TEXT = { min: 2, max: 1000 };

@Component({
  selector: 'app-ticket-comments',
  imports: [DatePipe, ReactiveFormsModule],
  templateUrl: './ticket-comments.component.html',
  styleUrl: './ticket-comments.component.scss',
})
export class TicketCommentsComponent {
  readonly ticketId = input.required<number>();

  private readonly fb = inject(FormBuilder);
  private readonly commentsService = inject(CommentsService);
  private readonly retry$ = new Subject<void>();

  protected readonly limits = TEXT;
  protected readonly comments = signal<TicketComment[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);
  protected readonly actionError = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    text: ['', [trimmedText(TEXT.min, TEXT.max)]],
  });

  constructor() {
    const fromInput$ = toObservable(this.ticketId).pipe(tap(() => this.comments.set(null)));

    merge(fromInput$, this.retry$.pipe(map(() => this.ticketId())))
      .pipe(
        tap(() => this.loadError.set(null)),
        switchMap((id) =>
          this.commentsService.list(id).pipe(
            catchError((error: HttpErrorResponse) => {
              this.loadError.set(toErrorMessage(error));
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((list) => {
        if (list) {
          this.comments.set(list);
        }
      });
  }

  protected get text() {
    return this.form.controls.text;
  }

  protected reload(): void {
    this.retry$.next();
  }

  protected submit(): void {
    if (this.saving()) {
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.actionError.set(null);

    this.commentsService
      .create(this.ticketId(), { text: this.text.value.trim() })
      .subscribe({
        next: (created) => {
          if (this.comments()) {
            this.comments.update((list) => [...(list ?? []), created]);
          } else {
            this.reload();
          }
          this.form.reset();
          this.saving.set(false);
        },
        error: (error: HttpErrorResponse) => {
          this.saving.set(false);
          const api =
            typeof error.error === 'object' && error.error !== null
              ? (error.error as ApiError)
              : null;

          if (error.status === 400 && api?.errors && applyServerErrors(this.form, api.errors)) {
            return;
          }
          this.actionError.set(toErrorMessage(error));
        },
      });
  }
}