import { HttpClient, HttpContext } from '@angular/common/http';
import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged, firstValueFrom, switchMap, of, catchError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SlugCheck } from '../../core/api/models';
import { SKIP_ERROR_TOAST } from '../../core/api/problem';
import { COUNTRIES, INDUSTRIES } from '../../core/api/reference';
import { ErrorMessages } from '../../core/errors/error-messages.service';
import { LocaleService } from '../../core/i18n/locale.service';
import { Turnstile } from './turnstile';

/** One form: the person, the organization and its web address. The trial organization is ready after confirming the email. */
@Component({
  selector: 'sp-sign-up',
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatIconModule, Turnstile],
  template: `
    @if (sentTo()) {
      <h1>{{ 'signUp.sentTitle' | translate }}</h1>
      <p data-testid="sign-up-sent">{{ 'signUp.sentText' | translate: { email: sentTo() } }}</p>
      <a mat-button routerLink="/sign-in">{{ 'signUp.toSignIn' | translate }}</a>
    } @else {
      <h1>{{ 'signUp.title' | translate }}</h1>
      <p class="sp-muted">{{ 'signUp.subtitle' | translate }}</p>
      @if (error()) { <p class="sp-form-error" role="alert" data-testid="form-error">{{ error() }}</p> }
      <form [formGroup]="form" (ngSubmit)="submit()" class="sp-stack">
        <mat-form-field>
          <mat-label>{{ 'fields.yourName' | translate }}</mat-label>
          <input matInput formControlName="name" autocomplete="name" data-testid="name" />
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ 'fields.workEmail' | translate }}</mat-label>
          <input matInput type="email" formControlName="email" autocomplete="email" data-testid="email" />
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ 'fields.password' | translate }}</mat-label>
          <input matInput type="password" formControlName="password" autocomplete="new-password" data-testid="password" />
          <mat-hint>{{ 'fields.passwordHint' | translate }}</mat-hint>
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ 'fields.organizationName' | translate }}</mat-label>
          <input matInput formControlName="organizationName" autocomplete="organization" data-testid="organization" />
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ 'fields.address' | translate }}</mat-label>
          <input matInput formControlName="slug" class="sp-code" dir="ltr" data-testid="slug" (input)="onSlugInput()" />
          <span matTextSuffix class="sp-code" dir="ltr">.smartprocure.app</span>
          @switch (slugState()) {
            @case ('ok') { <mat-hint data-testid="slug-ok">{{ 'signUp.slugAvailable' | translate }}</mat-hint> }
            @case ('taken') { <mat-hint class="bad">{{ 'signUp.slugUnavailable' | translate }}</mat-hint> }
            @default { <mat-hint>{{ 'signUp.slugHint' | translate }}</mat-hint> }
          }
        </mat-form-field>
        <div class="sp-row">
          <mat-form-field>
            <mat-label>{{ 'fields.industry' | translate }}</mat-label>
            <mat-select formControlName="industryCode" data-testid="industry">
              @for (industry of industries; track industry) {
                <mat-option [value]="industry">{{ 'industries.' + industry | translate }}</mat-option>
              }
            </mat-select>
          </mat-form-field>
          <mat-form-field>
            <mat-label>{{ 'fields.country' | translate }}</mat-label>
            <mat-select formControlName="countryCode" data-testid="country">
              @for (country of countries; track country.code) {
                <mat-option [value]="country.code">{{ locale.lang() === 'ar' ? country.ar : country.en }}</mat-option>
              }
            </mat-select>
          </mat-form-field>
        </div>
        <sp-turnstile (token)="captcha.set($event)" />
        <button mat-flat-button type="submit" [disabled]="form.invalid || busy() || slugState() === 'taken' || needsCaptcha()" data-testid="sign-up">
          {{ 'signUp.submit' | translate }}
        </button>
      </form>
      <p><a routerLink="/sign-in">{{ 'signUp.haveAccount' | translate }}</a></p>
    }
  `,
  styles: `
    h1 { font: var(--mat-sys-headline-small); margin-block: 0 8px; }
    .bad { color: var(--mat-sys-error); }
  `,
})
export class SignUp implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly errors = inject(ErrorMessages);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly locale = inject(LocaleService);
  protected readonly industries = INDUSTRIES;
  protected readonly countries = COUNTRIES;

  protected readonly form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(200)] }),
    email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
    password: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(10)] }),
    organizationName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(200)] }),
    slug: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/^[a-z0-9]+(-[a-z0-9]+)*$/), Validators.minLength(3)] }),
    industryCode: new FormControl('Restaurant', { nonNullable: true }),
    countryCode: new FormControl('SA', { nonNullable: true }),
  });
  protected readonly slugState = signal<'idle' | 'ok' | 'taken'>('idle');
  protected readonly captcha = signal<string | null>(null);
  protected readonly needsCaptcha = () => Turnstile.enabled && !this.captcha();
  protected readonly sentTo = signal('');
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  private slugEdited = false;

  ngOnInit(): void {
    // The address follows the organization name until the person edits it themselves.
    this.form.controls.organizationName.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((name) => {
      if (!this.slugEdited) this.form.controls.slug.setValue(slugify(name), { emitEvent: true });
    });
    this.form.controls.slug.valueChanges
      .pipe(
        debounceTime(350),
        distinctUntilChanged(),
        switchMap((slug) => {
          this.slugState.set('idle');
          if (this.form.controls.slug.invalid) return of(null);
          return this.http
            .get<SlugCheck>(`${environment.apiBase}/auth/slug-available`, { params: { slug }, context: new HttpContext().set(SKIP_ERROR_TOAST, true) })
            .pipe(catchError(() => of(null)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((check) => this.slugState.set(check === null ? 'idle' : check.available ? 'ok' : 'taken'));
  }

  protected onSlugInput(): void {
    this.slugEdited = true;
  }

  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      const value = this.form.getRawValue();
      await firstValueFrom(this.http.post(`${environment.apiBase}/auth/register`, {
        ...value,
        timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone,
        captchaToken: this.captcha(),
      }, { context: new HttpContext().set(SKIP_ERROR_TOAST, true) }));
      this.sentTo.set(value.email);
    } catch (e) {
      this.error.set(this.errors.of(e));
    } finally {
      this.busy.set(false);
    }
  }
}

/** "Al Nakheel Café" → "al-nakheel-cafe"; Arabic-only names give "" and the person types an address. */
export function slugify(name: string): string {
  return name
    .normalize('NFKD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .slice(0, 63);
}
