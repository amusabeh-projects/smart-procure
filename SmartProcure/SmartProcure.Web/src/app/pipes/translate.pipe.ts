import { Pipe, PipeTransform } from '@angular/core';
import { LanguageService } from '../shared/services/language.service';

/** {{ 'common.save' | translate }} or {{ 'dashboard.welcome' | translate: { name } }} — keys live in shared/i18n/en.ts and ar.ts. */
@Pipe({
  name: 'translate',
  standalone: true
})
export class TranslatePipe implements PipeTransform {
  constructor(private language: LanguageService) {}

  transform(key: string | null | undefined, params?: Record<string, unknown>): string {
    return key ? this.language.translate(key, params) : '';
  }
}
