import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { LocaleService } from './locale.service';

/** Tells the API which language to use for names (branches, roles) and messages. */
export const localeInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith(environment.apiBase)) return next(req);
  return next(req.clone({ setHeaders: { 'Accept-Language': inject(LocaleService).lang() } }));
};
