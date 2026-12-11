import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Me, MyPermissions, OnboardingState } from '../api/models';
import { SKIP_ERROR_TOAST } from '../api/problem';
import { Permissions } from '../api/reference';
import { AuthService } from '../auth/auth.service';

/**
 * Who is signed in, in which organization, and what they may do there (/me, /me/permissions). Loaded once per token
 * identity (session, organization, permissions version) and reloaded when that changes.
 */
@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly api = environment.apiBase;

  readonly me = signal<Me | null>(null);
  readonly access = signal<MyPermissions | null>(null);
  readonly completedSteps = signal<number[] | null>(null);
  private loadedFor: string | null = null;
  private loading: Promise<void> | null = null;

  readonly organization = computed(() => this.me()?.organization ?? null);
  readonly memberships = computed(() => this.me()?.memberships ?? []);
  readonly modules = computed(() => new Set(this.access()?.modules ?? []));
  private readonly granted = computed(() => new Set(this.access()?.permissions ?? []));

  /** The wizard's step 1 (organization profile) is not done yet, and this member could do it. */
  readonly needsOnboarding = computed(() => {
    const steps = this.completedSteps();
    return steps !== null && !steps.includes(1);
  });

  has(permission: string | readonly string[]): boolean {
    const wanted = typeof permission === 'string' ? [permission] : permission;
    return wanted.some((p) => this.granted().has(p));
  }

  /** Loads /me (and, inside an organization, permissions and wizard progress) unless already loaded for this token. */
  ensureLoaded(): Promise<void> {
    const claims = this.auth.claims();
    const key = claims ? `${claims.sid}|${claims.tid ?? ''}|${claims.pv ?? ''}` : null;
    if (key === null) {
      this.clear();
      return Promise.resolve();
    }
    if (key === this.loadedFor) return Promise.resolve();
    this.loading ??= this.load(key).finally(() => (this.loading = null));
    return this.loading;
  }

  async reload(): Promise<void> {
    this.loadedFor = null;
    await this.ensureLoaded();
  }

  clear(): void {
    this.loadedFor = null;
    this.me.set(null);
    this.access.set(null);
    this.completedSteps.set(null);
  }

  private async load(key: string): Promise<void> {
    const quiet = { context: new HttpContext().set(SKIP_ERROR_TOAST, true) };
    const me = await firstValueFrom(this.http.get<Me>(`${this.api}/me`, quiet));
    let access: MyPermissions | null = null;
    let steps: number[] | null = null;
    if (this.auth.tenantId()) {
      access = await firstValueFrom(this.http.get<MyPermissions>(`${this.api}/me/permissions`, quiet));
      if (access.permissions.includes(Permissions.settingsManage)) {
        const onboarding = await firstValueFrom(this.http.get<OnboardingState>(`${this.api}/onboarding`, quiet));
        steps = onboarding.completedSteps;
      }
    }
    this.me.set(me);
    this.access.set(access);
    this.completedSteps.set(steps);
    this.loadedFor = key;
  }
}
