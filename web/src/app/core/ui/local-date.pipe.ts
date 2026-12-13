import { formatDate } from '@angular/common';
import { Pipe, PipeTransform, inject } from '@angular/core';
import { LocaleService } from '../i18n/locale.service';

/** Dates in the interface language. Impure so a language switch re-renders them. */
@Pipe({ name: 'localDate', pure: false })
export class LocalDatePipe implements PipeTransform {
  private readonly locale = inject(LocaleService);

  transform(value: string | Date | null | undefined, format = 'medium'): string {
    return value ? formatDate(value, format, this.locale.locale()) : '';
  }
}
