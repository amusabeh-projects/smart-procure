import { HttpClient, HttpContext } from '@angular/common/http';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SKIP_ERROR_TOAST } from '../../core/api/problem';

/** The link from the confirmation email. An expired link offers a new one. */
@Component({
  selector: 'sp-confirm-email',
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, MatButtonModule, MatFormFieldModule, MatInputModule, MatProgressSpinnerModule],
  template: `
    @switch (state()) {
      @case ('working') { <mat-spinner diameter="40" /> }
      @case ('confirmed') {
        <h1>{{ 'confirmEmail.doneTitle' | translate }}</h1>
        <p data-testid="email-confirmed">{{ 'confirmEmail.doneText' | translate }}</p>
        <a mat-flat-button routerLink="/sign-in" data-testid="to-sign-in">{{ 'confirmEmail.signIn' | translate }}</a>
      }
      @case ('invalid') {
        <h1>{{ 'confirmEmail.invalidTitle' | translate }}</h1>
        <p>{{ 'errors.auth.link_invalid' | translate }}</p>
        @if (resent()) {
          <p class="sp-note" role="status">{{ 'signIn.resent' | translate }}</p>
        } @else {
          <form (submit)="$event.preventDefault(); resend()" class="sp-stack">
            <mat-form-field>
              <mat-label>{{ 'fields.email' | translate }}</mat-label>
              <input matInput type="email" [formControl]="email" />
            </mat-form-field>
            <button mat-flat-button type="submit" [disabled]="email.invalid">{{ 'signIn.resend' | translate }}</button>
          </form>
        }
      }
    }
  `,
  styles: `h1 { font: var(--mat-sys-headline-small); margin-block: 0 16px; }`,
})
export class ConfirmEmail implements OnInit {
  readonly token = input<string>('');
  private readonly http = inject(HttpClient);
  protected readonly state = signal<'working' | 'confirmed' | 'invalid'>('working');
  protected readonly resent = signal(false);
  protected readonly email = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] });
  private readonly quiet = { context: new HttpContext().set(SKIP_ERROR_TOAST, true) };

  async ngOnInit(): Promise<void> {
    try {
      await firstValueFrom(this.http.post(`${environment.apiBase}/auth/confirm-email`, { token: this.token() }, this.quiet));
      this.state.set('confirmed');
    } catch {
      this.state.set('invalid');
    }
  }

  protected async resend(): Promise<void> {
    await firstValueFrom(this.http.post(`${environment.apiBase}/auth/resend-confirmation`, { email: this.email.value }, this.quiet)).catch(() => undefined);
    this.resent.set(true);
  }
}
