/** Forma de los errores que devuelve la API (ProblemDetails). */
export interface ApiError {
  title: string;
  status: number;
  errors?: Record<string, string[]>;
  traceId?: string;
}