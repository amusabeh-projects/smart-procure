import { Component, OnInit, inject, input, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { TranslatePipe } from '@ngx-translate/core';
import { toDataURL } from 'qrcode';
import { AuthService } from '../../core/auth/auth.service';
import { ErrorMessages } from '../../core/errors/error-messages.service';

/**
 * Two-step sign-in setup: scan the QR code (or type the secret), confirm with one code, then keep the recovery codes.
 * Used on an owner's first sign-in (with the setup challenge) and from My account (signed in).
 */
@Component({
  selector: 'sp-mfa-setup',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, TranslatePipe],
  template: `
    @if (recoveryCodes(); as codes) {
      <h2>{{ 'mfa.recoveryTitle' | translate }}</h2>
      <p>{{ 'mfa.recoveryText' | translate }}</p>
      <ol class="codes sp-code" data-testid="recovery-codes">
        @for (code of codes; track code) { <li>{{ code }}</li> }
      </ol>
      <button mat-flat-button type="button" class="sp-full" (click)="finished.emit()" data-testid="recovery-done">
        {{ 'mfa.savedCodes' | translate }}
      </button>
    } @else {
      <h2>{{ 'mfa.setupTitle' | translate }}</h2>
      <p>{{ 'mfa.setupText' | translate }}</p>
      @if (qr()) { <img class="qr" [src]="qr()" [alt]="'mfa.qrAlt' | translate" width="200" height="200" /> }
      @if (secret()) {
        <p class="sp-muted">{{ 'mfa.manual' | translate }}</p>
        <p class="sp-code secret" data-testid="mfa-secret">{{ secret() }}</p>
      }
      @if (error()) { <p class="sp-form-error" role="alert">{{ error() }}</p> }
      <form (submit)="$event.preventDefault(); enable()">
        <mat-form-field class="sp-full">
          <mat-label>{{ 'mfa.code' | translate }}</mat-label>
          <input matInput [formControl]="code" inputmode="numeric" autocomplete="one-time-code" maxlength="6" data-testid="mfa-code" />
        </mat-form-field>
        <button mat-flat-button type="submit" class="sp-full" [disabled]="code.invalid || busy()" data-testid="mfa-enable">
          {{ 'mfa.turnOn' | translate }}
        </button>
      </form>
    }
  `,
  styles: `
    .qr { display: block; margin-inline: auto; margin-block: 8px 16px; }
    .secret { text-align: center; font-size: 1.05rem; word-break: break-all; }
    .codes { columns: 2; padding-inline-start: 24px; margin-block: 16px; }
  `,
})
export class MfaSetup implements OnInit {
  /** The setup challenge from sign-in, for an owner who has no session yet. */
  readonly challenge = input<string | undefined>(undefined);
  readonly finished = output<void>();

  private readonly auth = inject(AuthService);
  private readonly errors = inject(ErrorMessages);
  protected readonly code = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/^\d{6}$/)] });
  protected readonly secret = signal('');
  protected readonly qr = signal('');
  protected readonly recoveryCodes = signal<string[] | null>(null);
  protected readonly error = signal('');
  protected readonly busy = signal(false);

  async ngOnInit(): Promise<void> {
    try {
      const setup = await this.auth.startMfaSetup(this.challenge());
      this.secret.set(setup.secret.replace(/(.{4})/g, '$1 ').trim());
      this.qr.set(await toDataURL(setup.setupUri, { width: 200, margin: 1 }));
    } catch (e) {
      this.error.set(this.errors.of(e));
    }
  }

  protected async enable(): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      this.recoveryCodes.set(await this.auth.enableMfa(this.code.value, this.challenge()));
    } catch (e) {
      this.error.set(this.errors.of(e));
    } finally {
      this.busy.set(false);
    }
  }
}
