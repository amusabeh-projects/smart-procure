import { HttpClient, HttpContext } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SKIP_ERROR_TOAST } from '../../core/api/problem';
import { ErrorMessages } from '../../core/errors/error-messages.service';

/** The link from the reset email: a new password, and every device is signed out. */
@Component({
  selector: 'sp-reset-password',
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, MatButtonModule, MatFormFieldModule, MatInputModule],
  template: `
    <h1>{{ 'reset.title' | translate }}</h1>
    @if (done()) {
      <p class="sp-note" role="status">{{ 'reset.done' | translate }}</p>
      <a mat-flat-button routerLink="/sign-in">{{ 'confirmEmail.signIn' | translate }}</a>
    } @else {
      @if (error()) { <p class="sp-form-error" role="alert">{{ error() }}</p> }
      <form (submit)="$event.preventDefault(); save()" class="sp-stack">
        <mat-form-field>
          <mat-label>{{ 'fields.newPassword' | translate }}</mat-label>
          <input matInput type="password" [formControl]="password" autocomplete="new-password" />
          <mat-hint>{{ 'fields.passwordHint' | translate }}</mat-hint>
        </mat-form-field>
        <button mat-flat-button type="submit" [disabled]="password.invalid || busy()">{{ 'reset.submit' | translate }}</button>
      </form>
    }
  `,
  styles: `h1 { font: var(--mat-sys-headline-small); margin-block: 0 16px; }`,
})
export class ResetPassword {
  readonly token = input<string>('');
  private readonly http = inject(HttpClient);
  private readonly errors = inject(ErrorMessages);
  protected readonly password = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(10)] });
  protected readonly done = signal(false);
  protected readonly error = signal('');
  protected readonly busy = signal(false);

  protected async save(): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await firstValueFrom(this.http.post(`${environment.apiBase}/auth/reset-password`, { token: this.token(), newPassword: this.password.value }, {
        context: new HttpContext().set(SKIP_ERROR_TOAST, true),
      }));
      this.done.set(true);
    } catch (e) {
      this.error.set(this.errors.of(e));
    } finally {
      this.busy.set(false);
    }
  }
}
