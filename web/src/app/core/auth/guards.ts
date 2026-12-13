import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionService } from '../session/session.service';
import { AuthService } from './auth.service';

/** Signed in, or off to sign-in and back here afterwards. */
export const signedInGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  return auth.isSignedIn()
    ? true
    : inject(Router).createUrlTree(['/sign-in'], { queryParams: state.url !== '/' ? { returnUrl: state.url } : {} });
};

/** Only for people who are not signed in (sign-in, sign-up): the signed-in go home. */
export const signedOutGuard: CanActivateFn = () => (inject(AuthService).isSignedIn() ? inject(Router).createUrlTree(['/']) : true);

/** An organization is chosen (the token carries a tenant); otherwise pick one. */
export const tenantGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const session = inject(SessionService);
  if (!auth.tenantId()) return router.createUrlTree(['/select-organization']);
  await session.ensureLoaded();
  return true;
};

/** The member holds the permission (from /me/permissions). The API still checks every call. */
export function permissionGuard(permission: string | readonly string[]): CanActivateFn {
  return async () => {
    // Inject before awaiting: the injection context ends at the first await.
    const session = inject(SessionService);
    const router = inject(Router);
    await session.ensureLoaded();
    return session.has(permission) ? true : router.createUrlTree(['/']);
  };
}

/** Until the organization profile (wizard step 1) is saved, module screens send its managers to the wizard. */
export const onboardingGuard: CanActivateFn = async () => {
  const session = inject(SessionService);
  const router = inject(Router);
  await session.ensureLoaded();
  return session.needsOnboarding() ? router.createUrlTree(['/onboarding']) : true;
};
