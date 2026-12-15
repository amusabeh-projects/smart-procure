import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { UserRoles } from '../../models/enum/user-roles';

/** Owner and Admin only (organization settings, users). */
export const adminGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.getAccessToken()) {
    return router.createUrlTree(['/login']);
  }

  if (auth.hasRole(UserRoles.Owner, UserRoles.Admin)) {
    return true;
  }

  return router.createUrlTree(['/admin/dashboard']);
};
