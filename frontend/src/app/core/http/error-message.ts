import { HttpErrorResponse } from '@angular/common/http';
import { ApiError } from '../models/api-error';

/** Convierte un error HTTP en un mensaje legible para el usuario. */
export function toErrorMessage(error: HttpErrorResponse): string {
  if (error.status === 0) {
    return 'No se pudo conectar con el servidor. Revisa tu conexión e inténtalo nuevamente.';
  }

  const api =
    typeof error.error === 'object' && error.error !== null ? (error.error as ApiError) : null;

  switch (error.status) {
    case 400: {
      const first = api?.errors ? Object.values(api.errors).flat()[0] : undefined;
      return first ?? api?.title ?? 'Los datos enviados no son válidos.';
    }
    case 401:
      return 'Tu sesión expiró. Inicia sesión nuevamente.';
    case 404:
      return api?.title ?? 'El recurso solicitado no existe.';
    case 409:
      return api?.title ?? 'La operación no se puede realizar en el estado actual.';
    default: {
      const code = api?.traceId ? ` (código ${api.traceId})` : '';
      return `Ocurrió un error inesperado. Inténtalo nuevamente.${code}`;
    }
  }
}