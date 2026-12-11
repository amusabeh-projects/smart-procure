import { TranslateLoader, TranslationObject } from '@ngx-translate/core';
import { Observable, of } from 'rxjs';
import { AR } from './ar';
import { EN } from './en';

/** Both languages ship in the bundle: no flash of untranslated keys and nothing to fetch. */
export class StaticTranslateLoader implements TranslateLoader {
  getTranslation(lang: string): Observable<TranslationObject> {
    return of((lang === 'ar' ? AR : EN) as unknown as TranslationObject);
  }
}
