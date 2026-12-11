import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { SessionService } from '../session/session.service';
import { AuthService } from './auth.service';
import { onboardingGuard, permissionGuard, signedInGuard, signedOutGuard, tenantGuard } from './guards';
import { tokenResponse } from './test-token';

describe('guards', () => {
  let auth: AuthService;
  let session: SessionService;
  let router: Router;
  const route = {} as ActivatedRouteSnapshot;
  const state = (url: string) => ({ url }) as RouterStateSnapshot;
  const run = <T>(guard: (r: ActivatedRouteSnapshot, s: RouterStateSnapshot) => T, url = '/') =>
    TestBed.runInInjectionContext(() => guard(route, state(url)));

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    auth = TestBed.inject(AuthService);
    session = TestBed.inject(SessionService);
    router = TestBed.inject(Router);
    vi.spyOn(session, 'ensureLoaded').mockResolvedValue();
  });

  afterEach(() => auth.clear());

  it('signedInGuard sends visitors to sign-in and remembers where they were going', () => {
    const result = run(signedInGuard, '/members') as UrlTree;
    expect(router.serializeUrl(result)).toBe('/sign-in?returnUrl=%2Fmembers');
    auth.accept(tokenResponse());
    expect(run(signedInGuard)).toBe(true);
  });

  it('signedOutGuard sends signed-in people home', () => {
    expect(run(signedOutGuard)).toBe(true);
    auth.accept(tokenResponse());
    expect(router.serializeUrl(run(signedOutGuard) as UrlTree)).toBe('/');
  });

  it('tenantGuard asks for an organization when the token has none', async () => {
    auth.accept(tokenResponse());
    expect(router.serializeUrl((await run(tenantGuard)) as UrlTree)).toBe('/select-organization');
    auth.accept(tokenResponse({ tid: 't1' }));
    expect(await run(tenantGuard)).toBe(true);
  });

  it('permissionGuard lets through only members holding the permission', async () => {
    session.access.set({ pv: 1, permissions: ['Organization.User.View'], scopes: {}, modules: ['Organization'] });
    expect(await run(permissionGuard('Organization.User.View'))).toBe(true);
    expect(router.serializeUrl((await run(permissionGuard('Organization.Settings.Manage'))) as UrlTree)).toBe('/');
  });

  it('onboardingGuard sends managers to the wizard until the profile step is done', async () => {
    session.completedSteps.set([]);
    expect(router.serializeUrl((await run(onboardingGuard)) as UrlTree)).toBe('/onboarding');
    session.completedSteps.set([1]);
    expect(await run(onboardingGuard)).toBe(true);
    session.completedSteps.set(null); // members who cannot run the wizard are never sent there
    expect(await run(onboardingGuard)).toBe(true);
  });
});
