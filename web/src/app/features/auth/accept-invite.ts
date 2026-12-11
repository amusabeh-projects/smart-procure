import { HttpClient, HttpContext } from '@angular/common/http';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { InvitationInfo } from '../../core/api/models';
import { SKIP_ERROR_TOAST } from '../../core/api/problem';
import { AuthService } from '../../core/auth/auth.service';
import { ErrorMessages } from '../../core/errors/error-messages.service';
import { SessionService } from '../../core/session/session.service';

/**
 * The link from an invitation email. A new person chooses a name and password and is signed straight in; someone
 * who already has an account accepts while signed in as the invited email.
 */
@Component({
  selector: 'sp-accept-invite',
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, MatButtonModule, MatFormFieldModule, MatInputModule, MatProgressSpinnerModule],
  template: `
    @if (loading()) {
      <mat-spinner diameter="40" />
    } @else if (!info()) {
      <h1>{{ 'invite.invalidTitle' | translate }}</h1>
      <p>{{ 'errors.invite.invalid' | translate }}</p>
    } @else {
      <h1>{{ 'invite.title' | translate: { organization: info()!.organizationName } }}</h1>
      <p class="sp-muted">{{ 'invite.for' | translate: { email: info()!.email } }}</p>
      @if (error()) { <p class="sp-form-error" role="alert">{{ error() }}</p> }
      @if (!info()!.hasAccount) {
        <form [formGroup]="form" (ngSubmit)="join()" class="sp-stack">
          <mat-form-field>
            <mat-label>{{ 'fields.yourName' | translate }}</mat-label>
            <input matInput formControlName="displayName" autocomplete="name" data-testid="name" />
          </mat-form-field>
          <mat-form-field>
            <mat-label>{{ 'fields.password' | translate }}</mat-label>
            <input matInput type="password" formControlName="password" autocomplete="new-password" data-testid="password" />
            <mat-hint>{{ 'fields.passwordHint' | translate }}</mat-hint>
          </mat-form-field>
          <button mat-flat-button type="submit" [disabled]="form.invalid || busy()" data-testid="accept">{{ 'invite.join' | translate }}</button>
        </form>
      } @else if (auth.isSignedIn()) {
        <button mat-flat-button type="button" (click)="join()" [disabled]="busy()" data-testid="accept">{{ 'invite.join' | translate }}</button>
      } @else {
        <p>{{ 'invite.signInFirst' | translate }}</p>
        <a mat-flat-button routerLink="/sign-in" [queryParams]="{ returnUrl: selfUrl() }">{{ 'signIn.submit' | translate }}</a>
      }
    }
  `,
  styles: `h1 { font: var(--mat-sys-headline-small); margin-block: 0 8px; }`,
})
export class AcceptInvite implements OnInit {
  readonly token = input<string>('');
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly errors = inject(ErrorMessages);
  private readonly session = inject(SessionService);
  protected readonly auth = inject(AuthService);
  protected readonly info = signal<InvitationInfo | null>(null);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly form = new FormGroup({
    displayName: new FormControl('', { nonNullable: true }),
    password: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(10)] }),
  });
  private readonly quiet = { context: new HttpContext().set(SKIP_ERROR_TOAST, true) };

  async ngOnInit(): Promise<void> {
    try {
      this.info.set(await firstValueFrom(this.http.post<InvitationInfo>(`${environment.apiBase}/auth/invitations/preview`, { token: this.token() }, this.quiet)));
    } catch {
      this.info.set(null);
    } finally {
      this.loading.set(false);
    }
  }

  protected selfUrl(): string {
    return `/accept-invite?token=${encodeURIComponent(this.token())}`;
  }

  protected async join(): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      const { displayName, password } = this.form.getRawValue();
      const accepted = await firstValueFrom(this.http.post<{ tenantId: string }>(`${environment.apiBase}/auth/invitations/accept`, {
        token: this.token(),
        displayName: displayName || null,
        password: this.info()!.hasAccount ? null : password,
      }, this.quiet));

      if (!this.info()!.hasAccount) {
        // New account: sign in with the password just chosen (this organization is the only membership).
        const result = await this.auth.signIn(this.info()!.email, password);
        if (result.status !== 'signed_in') {
          await this.router.navigateByUrl('/sign-in');
          return;
        }
      } else if (this.auth.tenantId() !== accepted.tenantId) {
        await this.auth.switchTenant(accepted.tenantId);
      }
      await this.session.reload();
      await this.router.navigateByUrl('/');
    } catch (e) {
      this.error.set(this.errors.of(e));
    } finally {
      this.busy.set(false);
    }
  }
}
