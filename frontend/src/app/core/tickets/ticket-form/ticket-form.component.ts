import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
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
  private readonly ticketsService = inject(TicketsService);

  protected readonly titleLimits = TITLE;
  protected readonly descriptionLimits = DESCRIPTION;
  protected readonly priorityLabels = PRIORITY_LABELS;
  protected readonly priorities = Object.keys(PRIORITY_LABELS) as TicketPriority[];

  protected readonly form = this.fb.nonNullable.group({
    title: ['', [trimmedText(TITLE.min, TITLE.max)]],
    description: ['', [trimmedText(DESCRIPTION.min, DESCRIPTION.max)]],
    priority: ['Medium' as TicketPriority],
  });

  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected get title() {
    return this.form.controls.title;
  }

  protected get description() {
    return this.form.controls.description;
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errorMessage.set(null);

    this.ticketsService
      .create({
        title: value.title.trim(),
        description: value.description.trim(),
        priority: value.priority,
      })
      .subscribe({
        // En la F5 esto pasará a llevar al detalle del ticket creado.
        next: (ticket) => this.router.navigate(['/tickets', ticket.id]),
        error: (error: HttpErrorResponse) => {
          this.saving.set(false);
          this.handleError(error);
        },
      });
  }

  private handleError(error: HttpErrorResponse): void {
    const api =
      typeof error.error === 'object' && error.error !== null ? (error.error as ApiError) : null;

    if (error.status === 400 && api?.errors && this.applyServerErrors(api.errors)) {
      return;
    }

    this.errorMessage.set(toErrorMessage(error));
  }

  /** Muestra bajo cada campo el mensaje que devolvió la API. Devuelve true si logró ubicar alguno. */
  private applyServerErrors(errors: Record<string, string[]>): boolean {
    let applied = false;

    for (const [property, messages] of Object.entries(errors)) {
      const name = property.charAt(0).toLowerCase() + property.slice(1);
      const control = this.form.get(name);

      if (control && messages.length > 0) {
        control.setErrors({ server: messages[0] });
        control.markAsTouched();
        applied = true;
      }
    }

    return applied;
  }
}