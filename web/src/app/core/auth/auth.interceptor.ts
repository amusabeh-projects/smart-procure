import { HttpContextToken, HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SKIP_AUTH } from '../api/problem';
import { AuthService } from './auth.service';

const RETRIED = new HttpContextToken<boolean>(() => false);

/** A 401 from these means "wrong code or password", not "token expired": never refresh-and-retry them. */
const NO_RETRY = /\/auth\/(sign-in|mfa\/verify|refresh|sign-out|invitations\/accept|register)$/;

/**
 * Adds the bearer token to API calls. If the token is about to expire it refreshes first; on a 401 it refreshes once
 * and retries the request once. Parallel requests share the same refresh (AuthService.refresh is single-flight).
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  if (!req.url.startsWith(environment.apiBase) || req.context.get(SKIP_AUTH)) {
    return next(req);
  }

  const withToken = (request: HttpRequest<unknown>) => {
    const token = auth.accessToken();
    return token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;
  };

  const send = (request: HttpRequest<unknown>) =>
    next(withToken(request)).pipe(
      catchError((error: unknown) => {
        const retryable = error instanceof HttpErrorResponse && error.status === 401 && !request.context.get(RETRIED)
          && auth.isSignedIn() && !NO_RETRY.test(request.url);
        if (!retryable) return throwError(() => error);

        return from(auth.refresh()).pipe(
          switchMap((refreshed) => {
            if (!refreshed) {
              void auth.sessionEnded();
              return throwError(() => error);
            }
            const retry = request.clone({ context: request.context.set(RETRIED, true) });
            return next(withToken(retry));
          }),
        );
      }),
    );

  if (auth.isSignedIn() && auth.isExpiring() && !NO_RETRY.test(req.url)) {
    return from(auth.refresh()).pipe(switchMap(() => send(req)));
  }
  return send(req);
};
