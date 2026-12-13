import { DOCUMENT } from '@angular/common';
import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';

export type Lang = 'en' | 'ar';

const STORAGE_KEY = 'sp.lang';

/**
 * The interface language. Arabic switches the whole document to right-to-left; dates and numbers follow the
 * language through `locale()`. Only this preference is kept in localStorage (never a token).
 */
@Injectable({ providedIn: 'root' })
export class LocaleService {
  private readonly translate = inject(TranslateService);
  private readonly document = inject(DOCUMENT);

  readonly lang = signal<Lang>(initialLang());
  readonly dir = computed(() => (this.lang() === 'ar' ? 'rtl' : 'ltr'));
  /** For DatePipe / DecimalPipe: Arabic with Latin digits, the usual choice for business documents in the Gulf. */
  readonly locale = computed(() => (this.lang() === 'ar' ? 'ar' : 'en-US'));

  constructor() {
    effect(() => {
      const lang = this.lang();
      const html = this.document.documentElement;
      html.lang = lang;
      html.dir = this.dir();
      this.translate.use(lang);
      try {
        localStorage.setItem(STORAGE_KEY, lang);
      } catch {
        // Private mode or storage disabled: the choice lasts for this visit.
      }
    });
  }

  set(lang: Lang): void {
    this.lang.set(lang);
  }

  toggle(): void {
    this.lang.update((l) => (l === 'ar' ? 'en' : 'ar'));
  }
}

function initialLang(): Lang {
  try {
    const stored = localStorage.getItem(STORAGE_KEY);
    if (stored === 'en' || stored === 'ar') return stored;
  } catch {
    // ignore
  }
  return typeof navigator !== 'undefined' && navigator.language?.toLowerCase().startsWith('ar') ? 'ar' : 'en';
}
