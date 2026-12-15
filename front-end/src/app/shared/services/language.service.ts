import { Injectable } from '@angular/core';
import { AppAuthKeys } from '../constants/app-auth-keys';
import { en } from '../i18n/en';
import { ar } from '../i18n/ar';

export type AppLanguage = 'en' | 'ar';

/**
 * English / Arabic. Arabic switches the whole document to right-to-left. The choice is kept in localStorage;
 * switching reloads the page so every view, date and number re-renders in the new language.
 */
@Injectable({ providedIn: 'root' })
export class LanguageService {

  get current(): AppLanguage {
    try {
      const stored = localStorage.getItem(AppAuthKeys.LANGUAGE_KEY);
      if (stored === 'en' || stored === 'ar') return stored;
    } catch {
      // storage disabled
    }
    return navigator.language?.toLowerCase().startsWith('ar') ? 'ar' : 'en';
  }

  get isArabic(): boolean {
    return this.current === 'ar';
  }

  /** For DatePipe / DecimalPipe. */
  get locale(): string {
    return this.isArabic ? 'ar' : 'en-US';
  }

  /** Sent to the API so messages and lookup names come back in this language. */
  get acceptLanguage(): string {
    return this.isArabic ? 'ar-SA' : 'en-US';
  }

  translate(key: string, params?: Record<string, unknown>): string {
    const dictionary: Record<string, string> = this.isArabic ? ar : en;
    let text = dictionary[key] ?? en[key] ?? key;
    if (params) {
      for (const [name, value] of Object.entries(params)) {
        text = text.replace(new RegExp(`{{\\s*${name}\\s*}}`, 'g'), String(value ?? ''));
      }
    }
    return text;
  }

  apply(): void {
    const html = document.documentElement;
    html.lang = this.current;
    html.dir = this.isArabic ? 'rtl' : 'ltr';
  }

  set(language: AppLanguage, reload = true): void {
    if (language === this.current) return;
    try {
      localStorage.setItem(AppAuthKeys.LANGUAGE_KEY, language);
    } catch {
      // the choice lasts for this visit
    }
    if (reload) window.location.reload();
    else this.apply();
  }

  toggle(): void {
    this.set(this.isArabic ? 'en' : 'ar');
  }
}
