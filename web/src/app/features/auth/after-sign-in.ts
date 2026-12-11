import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { SessionService } from '../../core/session/session.service';

/** Where a fresh session goes: back to where the person was going, home, or the organization picker. */
export function afterSignIn(): (returnUrl?: string | null) => Promise<void> {
  const router = inject(Router);
  const auth = inject(AuthService);
  const session = inject(SessionService);
  return async (returnUrl) => {
    await session.reload();
    if (returnUrl && returnUrl.startsWith('/') && !returnUrl.startsWith('//')) {
      await router.navigateByUrl(returnUrl);
    } else {
      await router.navigateByUrl(auth.tenantId() ? '/' : '/select-organization');
    }
  };
}
