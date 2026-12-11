import { HttpClient, HttpContext } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatListModule } from '@angular/material/list';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SessionInfo } from '../../core/api/models';
import { SKIP_ERROR_TOAST } from '../../core/api/problem';
import { ErrorMessages } from '../../core/errors/error-messages.service';
import { Lang, LocaleService } from '../../core/i18n/locale.service';
import { SessionService } from '../../core/session/session.service';
import { LocalDatePipe } from '../../core/ui/local-date.pipe';
import { MfaSetup } from '../auth/mfa-setup';

/** My account: name and language, password, two-step sign-in, and the devices signed in. */
@Component({
  selector: 'sp-account-page',
  imports: [
    ReactiveFormsModule, TranslatePipe, LocalDatePipe, MfaSetup, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule,
    MatButtonModule, MatIconModule, MatListModule,
  ],
  template: `
    <div class="sp-page sp-stack">
      <div class="sp-page-header"><h1>{{ 'account.title' | translate }}</h1></div>

      <mat-card appearance="outlined">
        <mat-card-header><mat-card-title>{{ 'account.profile' | translate }}</mat-card-title>
          <mat-card-subtitle>{{ session.me()?.account?.email }}</mat-card-subtitle></mat-card-header>
        <mat-card-content>
          <form [formGroup]="profile" (ngSubmit)="saveProfile()" class="sp-row">
            <mat-form-field>
              <mat-label>{{ 'fields.displayName' | translate }}</mat-label>
              <input matInput formControlName="displayName" />
              <mat-hint>{{ 'account.namePerOrg' | translate }}</mat-hint>
            </mat-form-field>
            <mat-form-field>
              <mat-label>{{ 'fields.language' | translate }}</mat-label>
              <mat-select formControlName="preferredLanguage">
                <mat-option value="en">English</mat-option>
                <mat-option value="ar">العربية</mat-option>
              </mat-select>
            </mat-form-field>
            <button mat-flat-button type="submit" [disabled]="profile.invalid">{{ 'common.save' | translate }}</button>
          </form>
        </mat-card-content>
      </mat-card>

      <mat-card appearance="outlined">
        <mat-card-header><mat-card-title>{{ 'account.password' | translate }}</mat-card-title></mat-card-header>
        <mat-card-content>
          @if (passwordError()) { <p class="sp-form-error" role="alert">{{ passwordError() }}</p> }
          <form [formGroup]="password" (ngSubmit)="changePassword()" class="sp-row">
            <mat-form-field><mat-label>{{ 'fields.currentPassword' | translate }}</mat-label>
              <input matInput type="password" formControlName="currentPassword" autocomplete="current-password" /></mat-form-field>
            <mat-form-field><mat-label>{{ 'fields.newPassword' | translate }}</mat-label>
              <input matInput type="password" formControlName="newPassword" autocomplete="new-password" />
              <mat-hint>{{ 'fields.passwordHint' | translate }}</mat-hint></mat-form-field>
            <button mat-flat-button type="submit" [disabled]="password.invalid">{{ 'account.changePassword' | translate }}</button>
          </form>
        </mat-card-content>
      </mat-card>

      <mat-card appearance="outlined">
        <mat-card-header><mat-card-title>{{ 'account.mfa' | translate }}</mat-card-title>
          <mat-card-subtitle>{{ (session.me()?.account?.mfaEnabled ? 'account.mfaOn' : 'account.mfaOff') | translate }}</mat-card-subtitle></mat-card-header>
        <mat-card-content>
          @if (settingUp()) {
            <sp-mfa-setup (finished)="mfaChanged()" />
          } @else if (session.me()?.account?.mfaEnabled) {
            @if (mfaError()) { <p class="sp-form-error" role="alert">{{ mfaError() }}</p> }
            <form [formGroup]="disableMfa" (ngSubmit)="turnOffMfa()" class="sp-row">
              <mat-form-field><mat-label>{{ 'fields.password' | translate }}</mat-label><input matInput type="password" formControlName="password" /></mat-form-field>
              <mat-form-field><mat-label>{{ 'mfa.code' | translate }}</mat-label><input matInput formControlName="code" inputmode="numeric" /></mat-form-field>
              <button mat-stroked-button type="submit" [disabled]="disableMfa.invalid">{{ 'account.mfaTurnOff' | translate }}</button>
            </form>
          } @else {
            <button mat-flat-button type="button" (click)="settingUp.set(true)">{{ 'mfa.turnOn' | translate }}</button>
          }
        </mat-card-content>
      </mat-card>

      <mat-card appearance="outlined">
        <mat-card-header><mat-card-title>{{ 'account.devices' | translate }}</mat-card-title></mat-card-header>
        <mat-card-content>
          <mat-list>
            @for (s of sessions(); track s.sessionId) {
              <mat-list-item>
                <mat-icon matListItemIcon>devices</mat-icon>
                <span matListItemTitle>{{ device(s.userAgent) }} @if (s.isCurrent) { · {{ 'account.thisDevice' | translate }} }</span>
                <span matListItemLine>{{ 'account.lastUsed' | translate }}: {{ (s.lastUsedAt ?? s.startedAt) | localDate }} · {{ s.ipAddress }}</span>
                @if (!s.isCurrent) {
                  <button mat-button matListItemMeta type="button" (click)="revoke(s)">{{ 'nav.signOut' | translate }}</button>
                }
              </mat-list-item>
            }
          </mat-list>
        </mat-card-content>
      </mat-card>
    </div>
  `,
})
export class AccountPage implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly snackBar = inject(MatSnackBar);
  private readonly translate = inject(TranslateService);
  private readonly errors = inject(ErrorMessages);
  private readonly locale = inject(LocaleService);
  protected readonly session = inject(SessionService);
  private readonly api = environment.apiBase;
  private readonly quiet = { context: new HttpContext().set(SKIP_ERROR_TOAST, true) };

  protected readonly sessions = signal<SessionInfo[]>([]);
  protected readonly settingUp = signal(false);
  protected readonly passwordError = signal('');
  protected readonly mfaError = signal('');
  protected readonly profile = new FormGroup({
    displayName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(200)] }),
    preferredLanguage: new FormControl<Lang>('en', { nonNullable: true }),
  });
  protected readonly password = new FormGroup({
    currentPassword: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    newPassword: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(10)] }),
  });
  protected readonly disableMfa = new FormGroup({
    password: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    code: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });

  async ngOnInit(): Promise<void> {
    await this.session.ensureLoaded();
    const me = this.session.me();
    this.profile.reset({
      displayName: me?.organization?.displayName ?? '',
      preferredLanguage: me?.account.preferredLanguage === 'ar' ? 'ar' : 'en',
    });
    await this.loadSessions();
  }

  protected async saveProfile(): Promise<void> {
    const value = this.profile.getRawValue();
    await firstValueFrom(this.http.patch(`${this.api}/me`, value));
    this.locale.set(value.preferredLanguage);
    await this.session.reload();
    this.toast('account.saved');
  }

  protected async changePassword(): Promise<void> {
    this.passwordError.set('');
    try {
      await firstValueFrom(this.http.post(`${this.api}/auth/change-password`, this.password.getRawValue(), this.quiet));
      this.password.reset();
      this.toast('account.passwordChanged');
      await this.loadSessions(); // other devices were signed out
    } catch (e) {
      this.passwordError.set(this.errors.of(e));
    }
  }

  protected async turnOffMfa(): Promise<void> {
    this.mfaError.set('');
    try {
      await firstValueFrom(this.http.post(`${this.api}/auth/mfa/disable`, this.disableMfa.getRawValue(), this.quiet));
      this.disableMfa.reset();
      await this.mfaChanged();
    } catch (e) {
      this.mfaError.set(this.errors.of(e));
    }
  }

  protected async mfaChanged(): Promise<void> {
    this.settingUp.set(false);
    await this.session.reload();
  }

  protected async revoke(s: SessionInfo): Promise<void> {
    await firstValueFrom(this.http.delete(`${this.api}/auth/sessions/${s.sessionId}`));
    await this.loadSessions();
  }

  /** A short device name from the user agent. */
  protected device(agent: string | null): string {
    if (!agent) return this.translate.instant('account.unknownDevice');
    const browser = /Edg\//.test(agent) ? 'Edge' : /Chrome\//.test(agent) ? 'Chrome' : /Firefox\//.test(agent) ? 'Firefox' : /Safari\//.test(agent) ? 'Safari' : '';
    const os = /iPhone|iPad/.test(agent) ? 'iOS' : /Android/.test(agent) ? 'Android' : /Mac OS X/.test(agent) ? 'macOS' : /Windows/.test(agent) ? 'Windows' : /Linux/.test(agent) ? 'Linux' : '';
    return [browser, os].filter(Boolean).join(' · ') || agent.slice(0, 40);
  }

  private async loadSessions(): Promise<void> {
    this.sessions.set(await firstValueFrom(this.http.get<SessionInfo[]>(`${this.api}/auth/sessions`)));
  }

  private toast(key: string): void {
    this.snackBar.open(this.translate.instant(key), undefined, { duration: 4000 });
  }
}
