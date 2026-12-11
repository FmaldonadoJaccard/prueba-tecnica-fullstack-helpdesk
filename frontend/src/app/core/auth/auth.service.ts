import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LoginRequest, LoginResponse } from '../models/auth.models';

const STORAGE_KEY = 'helpdesk.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly _session = signal<LoginResponse | null>(this.readStoredSession());

  readonly displayName = computed(() => this._session()?.displayName ?? '');
  readonly isLoggedIn = computed(() => this._session() !== null);
  
  get token(): string | null {
    return this._session()?.accessToken ?? null;
  }

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${environment.apiUrl}/auth/login`, request)
      .pipe(tap((response) => this.saveSession(response)));
  }

  logout(): void {
    this.clearSession();
    this.router.navigate(['/login']);
  }

  /** Dice si hay una sesión vigente. Si el token ya venció, limpia la sesión. */
  isAuthenticated(): boolean {
    const session = this._session();
    if (!session) {
      return false;
    }
    if (this.isExpired(session)) {
      this.clearSession();
      return false;
    }
    return true;
  }

  private saveSession(session: LoginResponse): void {
    this._session.set(session);
    try {
      sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    } catch {
      // Si el navegador bloquea el almacenamiento, la sesión vive solo en memoria.
    }
  }

  private clearSession(): void {
    this._session.set(null);
    try {
      sessionStorage.removeItem(STORAGE_KEY);
    } catch {
      // Sin almacenamiento disponible no hay nada que borrar.
    }
  }

  private readStoredSession(): LoginResponse | null {
    try {
      const raw = sessionStorage.getItem(STORAGE_KEY);
      if (!raw) {
        return null;
      }
      const session = JSON.parse(raw) as LoginResponse;
      return this.isExpired(session) ? null : session;
    } catch {
      return null;
    }
  }

  private isExpired(session: LoginResponse): boolean {
    return new Date(session.expiresAtUtc).getTime() <= Date.now();
  }
}