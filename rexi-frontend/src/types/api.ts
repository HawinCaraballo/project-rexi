/**
 * Contratos de la API (docs/architecture/backend.md).
 * Los nombres van en inglés, igual que los DTO del backend en .NET.
 */

/** Respuesta estándar de la API. */
export interface ApiResponse<T> {
  data: T;
  message?: string;
}

/** Página de resultados para listas con paginación y filtros. */
export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

/** Error de la API (ProblemDetails, RFC 9457). */
export interface ApiError {
  status: number;
  title: string;
  detail?: string;
  /** Caso que la pantalla maneja distinto, como «clave-temporal». */
  code?: string;
  /** Errores de validación por campo (FluentValidation). */
  errors?: Record<string, string[]>;
}

/** Parámetros comunes de una lista. */
export interface ListParams {
  page?: number;
  pageSize?: number;
  search?: string;
  [filter: string]: string | number | boolean | undefined;
}
