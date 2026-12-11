import { HttpClient, HttpContext, HttpErrorResponse, HttpHeaders, HttpResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { MfaEnabled, MfaSetup, NextStep, TokenResponse } from '../api/models';
import { SKIP_AUTH, SKIP_ERROR_TOAST } from '../api/problem';
import { decodeToken } from './token';

export type SignInResult = { status: 'signed_in'; tenantId: string | null } | NextStep;

/** Refresh this long before the access token expires. */
export const REFRESH_LEAD_MS = 60_000;

/**
 * The session (Phase 3 spec section 9). The access token lives only in this signal, never in storage; the refresh token
 * is an HttpOnly cookie the app cannot read. A refresh runs 60 seconds before expiry and once after any 401, and
 * parallel callers share one refresh call.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly api = environment.apiBase;

  private readonly token = signal<string | null>(null);
  private refreshing: Promise<boolean> | null = null;
  private timer: ReturnType<typeof setTimeout> | undefined;

  readonly accessToken = this.token.asReadonly();
  readonly claims = computed(() => decodeToken(this.token()));
  readonly isSignedIn = computed(() => this.token() !== null);
  readonly tenantId = computed(() => this.claims()?.tid ?? null);

  async signIn(email: string, password: string): Promise<SignInResult> {
    const response = await firstValueFrom(
      this.http.post<TokenResponse | NextStep>(`${this.api}/auth/sign-in`, { email, password }, {
        observe: 'response',
        context: quiet(),
      }),
    );
    return this.afterSignInStep(response);
  }

  async verifyMfa(challenge: string, code: string): Promise<SignInResult> {
    const response = await firstValueFrom(
      this.http.post<TokenResponse | NextStep>(`${this.api}/auth/mfa/verify`, { challenge, code }, {
        observe: 'response',
        context: quiet(),
      }),
    );
    return this.afterSignInStep(response);
  }

  /** Signed in, or with the setup challenge an owner gets on a first sign-in. */
  startMfaSetup(challenge?: string): Promise<MfaSetup> {
    return firstValueFrom(this.http.post<MfaSetup>(`${this.api}/auth/mfa/setup`, { challenge: challenge ?? null }, { context: quiet() }));
  }

  async enableMfa(code: string, challenge?: string): Promise<string[]> {
    const result = await firstValueFrom(
      this.http.post<MfaEnabled>(`${this.api}/auth/mfa/enable`, { code, challenge: challenge ?? null }, { context: quiet() }),
    );
    if (result.session) this.accept(result.session);
    return result.recoveryCodes;
  }

  /** One refresh at a time: concurrent callers (parallel 401s, the timer) wait for the same call. */
  refresh(): Promise<boolean> {
    this.refreshing ??= this.refreshOnce().finally(() => (this.refreshing = null));
    return this.refreshing;
  }

  async switchTenant(tenantId: string): Promise<void> {
    const tokens = await firstValueFrom(this.http.post<TokenResponse>(`${this.api}/auth/switch-tenant`, { tenantId }));
    this.accept(tokens);
  }

  async signOut(): Promise<void> {
    try {
      await firstValueFrom(this.http.post(`${this.api}/auth/sign-out`, null, { headers: fromApp(), context: anonymous() }));
    } catch {
      // Signing out locally is what matters; the cookie expires on its own.
    }
    this.clear();
    await this.router.navigateByUrl('/sign-in');
  }

  /** The session cannot be refreshed: forget it and go to sign-in, coming back here afterwards. */
  async sessionEnded(): Promise<void> {
    this.clear();
    const returnUrl = this.router.url;
    await this.router.navigate(['/sign-in'], { queryParams: returnUrl && returnUrl !== '/' ? { returnUrl } : {} });
  }

  /** Stores a new access token and schedules its refresh. */
  accept(tokens: TokenResponse): void {
    this.token.set(tokens.accessToken);
    clearTimeout(this.timer);
    const due = new Date(tokens.expiresAt).getTime() - Date.now() - REFRESH_LEAD_MS;
    this.timer = setTimeout(() => void this.refresh(), Math.max(due, 5_000));
  }

  clear(): void {
    clearTimeout(this.timer);
    this.token.set(null);
  }

  /** True when the token will expire within a few seconds (requests refresh first instead of failing). */
  isExpiring(): boolean {
    const exp = this.claims()?.exp;
    return exp !== undefined && exp * 1000 - Date.now() < 5_000;
  }

  private async refreshOnce(attempt = 0): Promise<boolean> {
    try {
      const tokens = await firstValueFrom(
        this.http.post<TokenResponse>(`${this.api}/auth/refresh`, null, { headers: fromApp(), context: anonymous() }),
      );
      this.accept(tokens);
      return true;
    } catch (error) {
      // Another tab is rotating the same session right now: its new cookie arrives in a moment.
      if (error instanceof HttpErrorResponse && error.status === 409 && attempt === 0) {
        await new Promise((resolve) => setTimeout(resolve, 400));
        return this.refreshOnce(1);
      }
      this.clear();
      return false;
    }
  }

  private afterSignInStep(response: HttpResponse<TokenResponse | NextStep>): SignInResult {
    if (response.status === 202) return response.body as NextStep;
    const tokens = response.body as TokenResponse;
    this.accept(tokens);
    return { status: 'signed_in', tenantId: tokens.tenantId };
  }
}

/** The cookie endpoints require this header (a cross-site form cannot send it). */
function fromApp(): HttpHeaders {
  return new HttpHeaders({ 'X-Requested-With': 'XMLHttpRequest' });
}

function anonymous(): HttpContext {
  return new HttpContext().set(SKIP_AUTH, true).set(SKIP_ERROR_TOAST, true);
}

function quiet(): HttpContext {
  return new HttpContext().set(SKIP_ERROR_TOAST, true);
}
