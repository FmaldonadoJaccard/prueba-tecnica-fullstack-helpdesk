import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { LoginComponent } from './features/login/login.component';
import { TicketListComponent } from './features/Ticket-list/ticket-list.component';
import { TicketFormComponent } from './core/tickets/ticket-form/ticket-form.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'tickets/new', component: TicketFormComponent, canActivate: [authGuard] },
  { path: 'tickets', component: TicketListComponent, canActivate: [authGuard] },
  { path: '', pathMatch: 'full', redirectTo: 'tickets' },
  { path: '**', redirectTo: 'tickets' },
];