import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { LocaleService } from '../../core/i18n/locale.service';

/** Switches between English and Arabic; the label is the other language, in that language. */
@Component({
  selector: 'sp-language-toggle',
  imports: [MatButtonModule, MatIconModule],
  template: `
    <button mat-button type="button" (click)="locale.toggle()" data-testid="language-toggle"
            [attr.lang]="locale.lang() === 'ar' ? 'en' : 'ar'">
      <mat-icon>translate</mat-icon>
      {{ locale.lang() === 'ar' ? 'English' : 'العربية' }}
    </button>
  `,
})
export class LanguageToggle {
  protected readonly locale = inject(LocaleService);
}
