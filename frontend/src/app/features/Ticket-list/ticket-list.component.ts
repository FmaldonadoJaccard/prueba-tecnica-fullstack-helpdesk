import { Component, inject } from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-ticket-list',
  template: `
    <p>Sesión iniciada como {{ auth.displayName() }}</p>
    <button type="button" (click)="auth.logout()">Cerrar sesión</button>
  `,
})
export class TicketListComponent {
  protected readonly auth = inject(AuthService);
}