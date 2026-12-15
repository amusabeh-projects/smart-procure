import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';

/** Allows the roles listed in the route's data: { roles: [UserRoles.Owner, ...] }. */
export const roleGuard: CanActivateFn = (route: ActivatedRouteSnapshot) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const roles: number[] = route.data['roles'] ?? [];

  if (roles.length === 0 || auth.hasRole(...roles)) {
    return true;
  }

  return router.createUrlTree(['/admin/dashboard']);
};
