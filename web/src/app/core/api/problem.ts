import { HttpContextToken, HttpErrorResponse } from '@angular/common/http';

/** RFC 9457 problem details with SmartProcure's stable `code`. */
export interface Problem {
  status: number;
  title?: string;
  code?: string;
  errors?: Record<string, string[]>;
}

export function problemOf(error: unknown): Problem {
  if (error instanceof HttpErrorResponse) {
    const body = typeof error.error === 'object' && error.error !== null ? (error.error as Partial<Problem>) : {};
    return { ...body, status: error.status };
  }
  return { status: 0 };
}

/** The caller shows the error itself (a form field, an inline message); the error interceptor stays quiet. */
export const SKIP_ERROR_TOAST = new HttpContextToken<boolean>(() => false);

/** No bearer token and no refresh-and-retry: anonymous and cookie endpoints. */
export const SKIP_AUTH = new HttpContextToken<boolean>(() => false);
