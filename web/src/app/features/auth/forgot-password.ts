import { HttpClient, HttpContext } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SKIP_ERROR_TOAST } from '../../core/api/problem';

/** Always the same answer, whether or not the email has an account. */
@Component({
  selector: 'sp-forgot-password',
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, MatButtonModule, MatFormFieldModule, MatInputModule],
  template: `
    <h1>{{ 'forgot.title' | translate }}</h1>
    @if (sent()) {
      <p class="sp-note" role="status" data-testid="reset-sent">{{ 'forgot.sent' | translate }}</p>
    } @else {
      <p class="sp-muted">{{ 'forgot.text' | translate }}</p>
      <form (submit)="$event.preventDefault(); send()" class="sp-stack">
        <mat-form-field>
          <mat-label>{{ 'fields.email' | translate }}</mat-label>
          <input matInput type="email" [formControl]="email" autocomplete="username" data-testid="email" />
        </mat-form-field>
        <button mat-flat-button type="submit" [disabled]="email.invalid || busy()" data-testid="send-reset">{{ 'forgot.submit' | translate }}</button>
      </form>
    }
    <p><a routerLink="/sign-in">{{ 'forgot.back' | translate }}</a></p>
  `,
  styles: `h1 { font: var(--mat-sys-headline-small); margin-block: 0 16px; }`,
})
export class ForgotPassword {
  private readonly http = inject(HttpClient);
  protected readonly email = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] });
  protected readonly sent = signal(false);
  protected readonly busy = signal(false);

  protected async send(): Promise<void> {
    this.busy.set(true);
    await firstValueFrom(this.http.post(`${environment.apiBase}/auth/forgot-password`, { email: this.email.value }, {
      context: new HttpContext().set(SKIP_ERROR_TOAST, true),
    })).catch(() => undefined);
    this.busy.set(false);
    this.sent.set(true);
  }
}
