import { Injectable } from '@angular/core';
import {
  HttpEvent,
  HttpHandler,
  HttpInterceptor,
  HttpRequest,
  HttpErrorResponse,
} from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { AuthService } from '../../services/auth.service';
import { LanguageService } from '../../shared/services/language.service';


@Injectable()
export class AuthInterceptor implements HttpInterceptor {
  constructor(private readonly auth: AuthService, private readonly language: LanguageService) { }

  intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
  const token = this.auth.getAccessToken();

  // The API answers in the user's language (messages and Arabic lookup names).
  const headers: Record<string, string> = { 'Accept-Language': this.language.acceptLanguage };
  if (token) headers['Authorization'] = `Bearer ${token}`;

  const authReq = req.clone({ setHeaders: headers });

  return next.handle(authReq).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status === 401) {
        this.auth.logout();
      }
      return throwError(() => err);
    })
  );
}
}
