import { Injectable } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { LanguageService } from './language.service';

/** Short messages at the bottom of the screen (Material snack bar). Errors stay longer and use the error colours. */
@Injectable({ providedIn: 'root' })
export class ToastService {
  constructor(private snackBar: MatSnackBar, private language: LanguageService) {}

  success(message: string) {
    this.open(message, 4000);
  }

  info(message: string) {
    this.open(message, 4000);
  }

  warn(message: string) {
    this.open(message, 5000);
  }

  error(message: string) {
    this.open(message, 6000, 'sp-error-toast');
  }

  getErrorMessage(error: any): string {
    if (!error) return this.language.translate('errors.generic');

    if (typeof error === 'string') return error;

    if (error.status === 0) return this.language.translate('errors.network');
    if (error.status === 403) return this.language.translate('errors.forbidden');
    if (error.status >= 500) return this.language.translate('errors.server');

    if (error.error?.message) return error.error.message;

    if (error.error?.errors) {
      return Object.values(error.error.errors).flat().join(', ');
    }

    return typeof error.message === 'string'
      ? error.message
      : this.language.translate('errors.generic');
  }

  showError(error: any) {
    this.error(this.getErrorMessage(error));
  }

  private open(message: string, duration: number, panelClass?: string) {
    if (!message) return;
    this.snackBar.open(message, undefined, { duration, panelClass });
  }
}
