import { HttpClient, HttpContext } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal, viewChild } from '@angular/core';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatStepper, MatStepperModule } from '@angular/material/stepper';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { OnboardingState } from '../../core/api/models';
import { SKIP_ERROR_TOAST } from '../../core/api/problem';
import { CURRENCIES, TIME_ZONES } from '../../core/api/reference';
import { ErrorMessages } from '../../core/errors/error-messages.service';
import { SessionService } from '../../core/session/session.service';
import { InviteForm } from '../members/invite-form';

type PlaceGroup = FormGroup<{
  id: FormControl<string | null>;
  code: FormControl<string>;
  nameEn: FormControl<string>;
  nameAr: FormControl<string>;
  branchCode: FormControl<string>;
}>;

/**
 * The setup wizard (Phase 3 spec section 4): it confirms what the industry template guessed. Five steps; every step
 * after the first can be skipped; progress is saved on the server, so it resumes on any device.
 */
@Component({
  selector: 'sp-onboarding-wizard',
  imports: [
    ReactiveFormsModule, TranslatePipe, MatStepperModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule,
    MatIconModule, MatSlideToggleModule, MatProgressSpinnerModule, InviteForm,
  ],
  template: `
    <div class="sp-page">
      <div class="sp-page-header"><h1>{{ 'onboarding.title' | translate }}</h1></div>
      @if (error()) { <p class="sp-form-error" role="alert" data-testid="wizard-error">{{ error() }}</p> }
      @if (!state()) {
        <mat-spinner diameter="40" />
      } @else {
        <mat-stepper [linear]="false" [orientation]="'vertical'" #stepper class="stepper">
          <!-- 1. Organization profile -->
          <mat-step [completed]="done(1)" [label]="'onboarding.step1' | translate">
            <form [formGroup]="profile" (ngSubmit)="saveProfile()" class="sp-stack">
              <div class="sp-row">
                <mat-form-field><mat-label>{{ 'fields.nameEn' | translate }}</mat-label><input matInput formControlName="nameEn" data-testid="org-name-en" /></mat-form-field>
                <mat-form-field><mat-label>{{ 'fields.nameAr' | translate }}</mat-label><input matInput formControlName="nameAr" dir="rtl" data-testid="org-name-ar" /></mat-form-field>
              </div>
              <div class="sp-row">
                <mat-form-field><mat-label>{{ 'fields.legalName' | translate }}</mat-label><input matInput formControlName="legalName" /></mat-form-field>
                <mat-form-field><mat-label>{{ 'fields.taxNumber' | translate }}</mat-label><input matInput formControlName="taxNumber" dir="ltr" /></mat-form-field>
              </div>
              <div class="actions">
                <button mat-flat-button type="submit" [disabled]="profile.invalid || busy()" data-testid="save-1">{{ 'onboarding.saveContinue' | translate }}</button>
              </div>
            </form>
          </mat-step>

          <!-- 2. Region -->
          <mat-step [completed]="done(2)" [label]="'onboarding.step2' | translate">
            <form [formGroup]="region" (ngSubmit)="saveRegion()" class="sp-stack">
              <div class="sp-row">
                <mat-form-field>
                  <mat-label>{{ 'fields.currency' | translate }}</mat-label>
                  <mat-select formControlName="baseCurrency">
                    @for (c of currencies; track c) { <mat-option [value]="c">{{ c }}</mat-option> }
                  </mat-select>
                  @if (state()!.region.currencyLocked) { <mat-hint>{{ 'onboarding.currencyLocked' | translate }}</mat-hint> }
                </mat-form-field>
                <mat-form-field>
                  <mat-label>{{ 'fields.orgLanguage' | translate }}</mat-label>
                  <mat-select formControlName="language">
                    <mat-option value="en">English</mat-option>
                    <mat-option value="ar">العربية</mat-option>
                  </mat-select>
                </mat-form-field>
              </div>
              <div class="sp-row">
                <mat-form-field>
                  <mat-label>{{ 'fields.timeZone' | translate }}</mat-label>
                  <mat-select formControlName="timeZone">
                    @for (z of timeZones(); track z) { <mat-option [value]="z">{{ z }}</mat-option> }
                  </mat-select>
                </mat-form-field>
                <mat-form-field>
                  <mat-label>{{ 'fields.fiscalYearStart' | translate }}</mat-label>
                  <mat-select formControlName="fiscalYearStartMonth">
                    @for (m of months; track m) { <mat-option [value]="m">{{ 'months.' + m | translate }}</mat-option> }
                  </mat-select>
                </mat-form-field>
              </div>
              <div class="actions">
                <button mat-button type="button" (click)="skip(2)" data-testid="skip-2">{{ 'onboarding.skip' | translate }}</button>
                <button mat-flat-button type="submit" [disabled]="region.invalid || busy()">{{ 'onboarding.saveContinue' | translate }}</button>
              </div>
            </form>
          </mat-step>

          <!-- 3. Branches and stores -->
          <mat-step [completed]="done(3)" [label]="'onboarding.step3' | translate">
            <p class="sp-muted">{{ 'onboarding.placesText' | translate: limitsText() }}</p>
            <h3>{{ 'onboarding.branches' | translate }}</h3>
            @for (b of branches.controls; track $index) {
              <div class="sp-row" [formGroup]="b">
                <mat-form-field class="code"><mat-label>{{ 'fields.code' | translate }}</mat-label><input matInput formControlName="code" dir="ltr" [readonly]="!!b.value.id" /></mat-form-field>
                <mat-form-field><mat-label>{{ 'fields.nameEn' | translate }}</mat-label><input matInput formControlName="nameEn" /></mat-form-field>
                <mat-form-field><mat-label>{{ 'fields.nameAr' | translate }}</mat-label><input matInput formControlName="nameAr" dir="rtl" /></mat-form-field>
              </div>
            }
            <button mat-button type="button" (click)="addBranch()" [disabled]="!canAdd('Branches', branches.length)"><mat-icon>add</mat-icon>{{ 'onboarding.addBranch' | translate }}</button>
            <h3>{{ 'onboarding.stores' | translate }}</h3>
            @for (w of warehouses.controls; track $index) {
              <div class="sp-row" [formGroup]="w">
                <mat-form-field class="code"><mat-label>{{ 'fields.code' | translate }}</mat-label><input matInput formControlName="code" dir="ltr" [readonly]="!!w.value.id" /></mat-form-field>
                <mat-form-field><mat-label>{{ 'fields.nameEn' | translate }}</mat-label><input matInput formControlName="nameEn" /></mat-form-field>
                <mat-form-field><mat-label>{{ 'fields.nameAr' | translate }}</mat-label><input matInput formControlName="nameAr" dir="rtl" /></mat-form-field>
                @if (!w.value.id) {
                  <mat-form-field>
                    <mat-label>{{ 'members.branch' | translate }}</mat-label>
                    <mat-select formControlName="branchCode">
                      @for (b of branches.controls; track $index) { <mat-option [value]="b.value.code">{{ b.value.code }}</mat-option> }
                    </mat-select>
                  </mat-form-field>
                }
              </div>
            }
            <button mat-button type="button" (click)="addStore()" [disabled]="!canAdd('Warehouses', warehouses.length)"><mat-icon>add</mat-icon>{{ 'onboarding.addStore' | translate }}</button>
            <div class="actions">
              <button mat-button type="button" (click)="skip(3)" data-testid="skip-3">{{ 'onboarding.skip' | translate }}</button>
              <button mat-flat-button type="button" (click)="savePlaces()" [disabled]="branches.invalid || warehouses.invalid || busy()">{{ 'onboarding.saveContinue' | translate }}</button>
            </div>
          </mat-step>

          <!-- 4. Modules -->
          <mat-step [completed]="done(4)" [label]="'onboarding.step4' | translate">
            <div class="sp-stack">
              @for (m of state()!.modules; track m.code) {
                <mat-slide-toggle [checked]="modules()[m.code]" (change)="setModule(m.code, $event.checked)" [disabled]="m.core || !m.inPlan">
                  {{ 'modules.' + m.code | translate }}
                  @if (m.core) { <span class="sp-muted"> — {{ 'onboarding.alwaysOn' | translate }}</span> }
                  @else if (!m.inPlan) { <span class="sp-muted"> — {{ 'onboarding.notInPlan' | translate }}</span> }
                </mat-slide-toggle>
              }
            </div>
            <div class="actions">
              <button mat-button type="button" (click)="skip(4)" data-testid="skip-4">{{ 'onboarding.skip' | translate }}</button>
              <button mat-flat-button type="button" (click)="saveModules()" [disabled]="busy()">{{ 'onboarding.saveContinue' | translate }}</button>
            </div>
          </mat-step>

          <!-- 5. Team -->
          <mat-step [completed]="done(5)" [label]="'onboarding.step5' | translate">
            <p class="sp-muted">{{ 'onboarding.teamText' | translate }}</p>
            <sp-invite-form (invited)="invited.set(invited() + 1)" />
            @if (invited()) { <p class="sp-note" role="status" data-testid="invited-count">{{ 'onboarding.invitedCount' | translate: { count: invited() } }}</p> }
            <div class="actions">
              <button mat-flat-button type="button" (click)="finish()" [disabled]="busy()" data-testid="finish">{{ 'onboarding.finish' | translate }}</button>
            </div>
          </mat-step>
        </mat-stepper>
      }
    </div>
  `,
  styles: `
    .stepper { background: var(--mat-sys-surface); border-radius: 12px; }
    .actions { display: flex; justify-content: flex-end; gap: 8px; margin-block-start: 12px; }
    .code { flex: 0 1 140px !important; }
    h3 { font: var(--mat-sys-title-small); margin-block: 16px 4px; }
  `,
})
export class OnboardingWizard implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly session = inject(SessionService);
  private readonly errors = inject(ErrorMessages);
  private readonly stepper = viewChild<MatStepper>('stepper');
  private readonly api = `${environment.apiBase}/onboarding`;
  private readonly quiet = { context: new HttpContext().set(SKIP_ERROR_TOAST, true) };

  protected readonly currencies = CURRENCIES;
  protected readonly months = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
  protected readonly state = signal<OnboardingState | null>(null);
  protected readonly modules = signal<Record<string, boolean>>({});
  protected readonly invited = signal(0);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly timeZones = computed(() => {
    const current = this.state()?.region.timeZone;
    return current && !TIME_ZONES.includes(current) ? [current, ...TIME_ZONES] : TIME_ZONES;
  });
  protected readonly limitsText = computed(() => {
    const limits = this.state()?.limits ?? {};
    return { branches: limits['Branches']?.max ?? '∞', stores: limits['Warehouses']?.max ?? '∞' };
  });

  protected readonly profile = new FormGroup({
    nameEn: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(200)] }),
    nameAr: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(200)] }),
    legalName: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(300)] }),
    taxNumber: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50)] }),
  });
  protected readonly region = new FormGroup({
    baseCurrency: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    language: new FormControl('en', { nonNullable: true }),
    timeZone: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    fiscalYearStartMonth: new FormControl(1, { nonNullable: true }),
  });
  protected readonly branches = new FormArray<PlaceGroup>([]);
  protected readonly warehouses = new FormArray<PlaceGroup>([]);

  async ngOnInit(): Promise<void> {
    await this.load();
    // Resume at the first step not done yet.
    const next = [1, 2, 3, 4, 5].find((s) => !this.done(s));
    setTimeout(() => {
      const stepper = this.stepper();
      if (stepper && next) stepper.selectedIndex = next - 1;
    });
  }

  protected done(step: number): boolean {
    return this.state()?.completedSteps.includes(step) ?? false;
  }

  protected canAdd(limit: string, count: number): boolean {
    const max = this.state()?.limits[limit]?.max;
    return max === null || max === undefined || count < max;
  }

  protected addBranch(): void {
    this.branches.push(place(null, '', '', '', ''));
  }

  protected addStore(): void {
    this.warehouses.push(place(null, '', '', '', this.branches.at(0)?.value.code ?? ''));
  }

  protected setModule(code: string, on: boolean): void {
    this.modules.update((m) => ({ ...m, [code]: on }));
  }

  protected saveProfile(): Promise<void> {
    const v = this.profile.getRawValue();
    return this.save(1, { nameEn: v.nameEn, nameAr: v.nameAr || null, legalName: v.legalName || null, taxNumber: v.taxNumber || null });
  }

  protected saveRegion(): Promise<void> {
    return this.save(2, this.region.getRawValue());
  }

  protected savePlaces(): Promise<void> {
    const item = (g: PlaceGroup) => {
      const v = g.getRawValue();
      return { id: v.id, code: v.id ? null : v.code, nameEn: v.nameEn, nameAr: v.nameAr || null };
    };
    return this.save(3, {
      branches: this.branches.controls.map(item),
      warehouses: this.warehouses.controls.map((g) => ({ ...item(g), branchCode: g.value.id ? null : g.value.branchCode })),
    });
  }

  protected saveModules(): Promise<void> {
    const changes = Object.fromEntries(this.state()!.modules.filter((m) => !m.core && m.inPlan).map((m) => [m.code, this.modules()[m.code]]));
    return this.save(4, { modules: changes });
  }

  protected skip(step: number): Promise<void> {
    return this.save(step, {}, true);
  }

  protected async finish(): Promise<void> {
    await this.save(5, {});
    await this.router.navigateByUrl('/');
  }

  private async save(step: number, body: unknown, skip = false): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await firstValueFrom(this.http.put(`${this.api}/${step}`, body, { ...this.quiet, params: skip ? { skip: 'true' } : {} }));
      await this.load();
      // Names, modules and permissions may have changed: the shell's menu and switcher follow.
      await this.session.reload();
      if (step < 5) this.stepper()?.next();
    } catch (e) {
      this.error.set(this.errors.of(e));
    } finally {
      this.busy.set(false);
    }
  }

  private async load(): Promise<void> {
    const state = await firstValueFrom(this.http.get<OnboardingState>(this.api, this.quiet));
    this.state.set(state);
    this.profile.reset({
      nameEn: state.profile.nameEn,
      nameAr: state.profile.nameAr ?? '',
      legalName: state.profile.legalName ?? '',
      taxNumber: state.profile.taxNumber ?? '',
    });
    this.region.reset(state.region);
    if (state.region.currencyLocked) this.region.controls.baseCurrency.disable();
    this.branches.clear();
    this.warehouses.clear();
    for (const b of state.branches) {
      this.branches.push(place(b.id, b.code, b.nameEn, b.nameAr ?? '', ''));
      for (const w of b.warehouses) this.warehouses.push(place(w.id, w.code, w.nameEn, w.nameAr ?? '', b.code));
    }
    this.modules.set(Object.fromEntries(state.modules.map((m) => [m.code, m.enabled])));
  }
}

function place(id: string | null, code: string, nameEn: string, nameAr: string, branchCode: string): PlaceGroup {
  return new FormGroup({
    id: new FormControl<string | null>(id),
    code: new FormControl(code, { nonNullable: true, validators: [Validators.required, Validators.pattern(/^[A-Za-z0-9_-]{1,20}$/)] }),
    nameEn: new FormControl(nameEn, { nonNullable: true, validators: [Validators.required, Validators.maxLength(200)] }),
    nameAr: new FormControl(nameAr, { nonNullable: true, validators: [Validators.maxLength(200)] }),
    branchCode: new FormControl(branchCode, { nonNullable: true }),
  });
}
