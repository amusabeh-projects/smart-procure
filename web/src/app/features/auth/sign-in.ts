import { HttpClient, HttpContext } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SKIP_ERROR_TOAST, problemOf } from '../../core/api/problem';
import { AuthService, SignInResult } from '../../core/auth/auth.service';
import { ErrorMessages } from '../../core/errors/error-messages.service';
import { afterSignIn } from './after-sign-in';
import { MfaSetup } from './mfa-setup';

type Step = 'password' | 'code' | 'setup';

@Component({
  selector: 'sp-sign-in',
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, MatButtonModule, MatFormFieldModule, MatInputModule, MfaSetup],
  template: `
    @switch (step()) {
      @case ('password') {
        <h1>{{ 'signIn.title' | translate }}</h1>
        @if (error()) {
          <p class="sp-form-error" role="alert" data-testid="form-error">{{ error() }}</p>
          @if (unconfirmed()) {
            <button mat-button type="button" (click)="resend()">{{ 'signIn.resend' | translate }}</button>
          }
        }
        @if (notice()) { <p class="sp-note" role="status">{{ notice() }}</p> }
        <form [formGroup]="form" (ngSubmit)="signIn()" class="sp-stack">
          <mat-form-field>
            <mat-label>{{ 'fields.email' | translate }}</mat-label>
            <input matInput type="email" formControlName="email" autocomplete="username" data-testid="email" />
          </mat-form-field>
          <mat-form-field>
            <mat-label>{{ 'fields.password' | translate }}</mat-label>
            <input matInput type="password" formControlName="password" autocomplete="current-password" data-testid="password" />
          </mat-form-field>
          <button mat-flat-button type="submit" [disabled]="form.invalid || busy()" data-testid="sign-in">
            {{ 'signIn.submit' | translate }}
          </button>
        </form>
        <p class="links">
          <a routerLink="/forgot-password">{{ 'signIn.forgot' | translate }}</a>
          <a routerLink="/sign-up">{{ 'signIn.noAccount' | translate }}</a>
        </p>
      }
      @case ('code') {
        <h1>{{ 'mfa.verifyTitle' | translate }}</h1>
        <p>{{ (recovery() ? 'mfa.recoveryPrompt' : 'mfa.verifyText') | translate }}</p>
        @if (error()) { <p class="sp-form-error" role="alert">{{ error() }}</p> }
        <form (submit)="$event.preventDefault(); verify()" class="sp-stack">
          <mat-form-field>
            <mat-label>{{ (recovery() ? 'mfa.recoveryCode' : 'mfa.code') | translate }}</mat-label>
            <input matInput [formControl]="code" autocomplete="one-time-code" data-testid="mfa-code" />
          </mat-form-field>
          <button mat-flat-button type="submit" [disabled]="code.invalid || busy()" data-testid="mfa-verify">
            {{ 'mfa.verify' | translate }}
          </button>
        </form>
        <button mat-button type="button" (click)="recovery.set(!recovery())">
          {{ (recovery() ? 'mfa.useApp' : 'mfa.useRecovery') | translate }}
        </button>
      }
      @case ('setup') {
        <p class="sp-note">{{ 'mfa.requiredForOwners' | translate }}</p>
        <sp-mfa-setup [challenge]="challenge" (finished)="done()" />
      }
    }
  `,
  styles: `
    h1 { font: var(--mat-sys-headline-small); margin-block: 0 16px; }
    .links { display: flex; justify-content: space-between; margin-block-start: 16px; }
  `,
})
export class SignIn {
  /** Where to go after signing in (bound from the query string). */
  readonly returnUrl = input<string | undefined>(undefined);

  private readonly auth = inject(AuthService);
  private readonly http = inject(HttpClient);
  private readonly errors = inject(ErrorMessages);
  private readonly translate = inject(TranslateService);
  private readonly navigate = afterSignIn();

  protected readonly form = new FormGroup({
    email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
    password: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });
  protected readonly code = new FormControl('', { nonNullable: true, validators: [Validators.required] });
  protected readonly step = signal<Step>('password');
  protected readonly recovery = signal(false);
  protected readonly error = signal('');
  protected readonly notice = signal('');
  protected readonly unconfirmed = signal(false);
  protected readonly busy = signal(false);
  protected challenge = '';

  protected signIn(): Promise<void> {
    const { email, password } = this.form.getRawValue();
    return this.run(() => this.auth.signIn(email, password));
  }

  protected verify(): Promise<void> {
    return this.run(() => this.auth.verifyMfa(this.challenge, this.code.value.trim()));
  }

  protected done(): Promise<void> {
    return this.navigate(this.returnUrl());
  }

  protected async resend(): Promise<void> {
    await firstValueFrom(this.http.post(`${environment.apiBase}/auth/resend-confirmation`, { email: this.form.controls.email.value }, {
      context: new HttpContext().set(SKIP_ERROR_TOAST, true),
    })).catch(() => undefined);
    this.error.set('');
    this.notice.set(this.translate.instant('signIn.resent'));
  }

  private async run(action: () => Promise<SignInResult>): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    this.notice.set('');
    this.unconfirmed.set(false);
    try {
      const result = await action();
      if (result.status === 'signed_in') {
        await this.done();
      } else {
        this.challenge = result.challenge;
        this.code.reset();
        this.step.set(result.status === 'mfa_required' ? 'code' : 'setup');
      }
    } catch (e) {
      this.unconfirmed.set(problemOf(e).code === 'auth.email_unconfirmed');
      this.error.set(this.errors.of(e));
    } finally {
      this.busy.set(false);
    }
  }
}
