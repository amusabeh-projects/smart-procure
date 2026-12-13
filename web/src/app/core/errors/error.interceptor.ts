import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, throwError } from 'rxjs';
import { SKIP_ERROR_TOAST } from '../api/problem';
import { ErrorMessages } from './error-messages.service';

/** Shows a translated toast for failed API calls, unless the caller handles the error itself (SKIP_ERROR_TOAST). */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const snackBar = inject(MatSnackBar);
  const messages = inject(ErrorMessages);
  return next(req).pipe(
    catchError((error: unknown) => {
      // 401s are the auth interceptor's business (refresh, or back to sign-in).
      if (!req.context.get(SKIP_ERROR_TOAST) && !(error instanceof HttpErrorResponse && error.status === 401)) {
        snackBar.open(messages.of(error), undefined, { duration: 6000, panelClass: 'sp-error-toast' });
      }
      return throwError(() => error);
    }),
  );
};
