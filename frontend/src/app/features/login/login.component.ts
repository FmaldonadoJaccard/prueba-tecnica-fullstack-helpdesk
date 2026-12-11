import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import {AuthService} from '../../core/auth/auth.service';
import { ApiError } from '../../core/models/api-error';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(255)]],
    password: ['', [Validators.required, Validators.maxLength(200)]],
  });

  protected readonly loading = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.errorMessage.set(null);

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => {
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
        this.router.navigateByUrl(this.safeReturnUrl(returnUrl));
      },
      error: (error: HttpErrorResponse) => {
        this.loading.set(false);
        this.errorMessage.set(this.toMessage(error));
      },
    });
  }

  /** Solo se acepta una ruta interna de la app, nunca una URL externa. */
  private safeReturnUrl(url: string | null): string {
    return url && url.startsWith('/') && !url.startsWith('//') ? url : '/tickets';
  }

  private toMessage(error: HttpErrorResponse): string {
    if (error.status === 0) {
      return 'No se pudo conectar con el servidor. Inténtalo nuevamente.';
    }

    const api = error.error as ApiError | null;

    if (error.status === 400 && api?.errors) {
      const first = Object.values(api.errors).flat()[0];
      return first ?? 'Los datos enviados no son válidos.';
    }

    if (error.status === 401) {
      return api?.title ?? 'Credenciales inválidas.';
    }

    return 'Ocurrió un error inesperado. Inténtalo nuevamente.';
  }
}