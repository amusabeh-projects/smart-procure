import { registerLocaleData } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import localeAr from '@angular/common/locales/ar';
import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { MatIconRegistry } from '@angular/material/icon';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { provideTranslateLoader, provideTranslateService } from '@ngx-translate/core';
import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth.interceptor';
import { AuthService } from './core/auth/auth.service';
import { errorInterceptor } from './core/errors/error.interceptor';
import { localeInterceptor } from './core/i18n/locale.interceptor';
import { LocaleService } from './core/i18n/locale.service';
import { StaticTranslateLoader } from './core/i18n/static-loader';

registerLocaleData(localeAr);

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    // Order matters: the error toast sees the final outcome, after the auth interceptor's refresh-and-retry.
    provideHttpClient(withInterceptors([errorInterceptor, localeInterceptor, authInterceptor])),
    provideTranslateService({ loader: provideTranslateLoader(StaticTranslateLoader), fallbackLang: 'en' }),
    provideAppInitializer(async () => {
      inject(MatIconRegistry).setDefaultFontSetClass('material-symbols-outlined');
      inject(LocaleService); // applies the language and direction before the first screen
      // A returning visitor still has the refresh cookie: get an access token before the first route runs.
      await inject(AuthService).refresh();
    }),
  ],
};
