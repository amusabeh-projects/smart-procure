import { Routes } from '@angular/router';
import { Permissions } from './core/api/reference';
import { onboardingGuard, permissionGuard, signedInGuard, signedOutGuard, tenantGuard } from './core/auth/guards';
import { PublicLayout } from './features/shell/public-layout';
import { ShellLayout } from './features/shell/shell-layout';

export const routes: Routes = [
  // The signed-in layout comes first: both layouts sit on '' and the router takes the first that matches "/".
  {
    path: '',
    component: ShellLayout,
    canActivate: [signedInGuard, tenantGuard],
    children: [
      { path: '', pathMatch: 'full', loadComponent: () => import('./features/shell/dashboard').then((m) => m.Dashboard) },
      {
        path: 'onboarding',
        canActivate: [permissionGuard(Permissions.settingsManage)],
        loadComponent: () => import('./features/onboarding/onboarding-wizard').then((m) => m.OnboardingWizard),
      },
      {
        path: 'members',
        canActivate: [permissionGuard(Permissions.userView)],
        loadComponent: () => import('./features/members/members-page').then((m) => m.MembersPage),
      },
      { path: 'account', loadComponent: () => import('./features/account/account-page').then((m) => m.AccountPage) },
      {
        // Module screens arrive in later phases; the navigation already shows what the plan and permissions allow.
        path: 'm/:module',
        canActivate: [onboardingGuard],
        loadComponent: () => import('./features/shell/coming-soon').then((m) => m.ComingSoon),
      },
    ],
  },
  {
    path: '',
    component: PublicLayout,
    children: [
      { path: 'sign-in', canActivate: [signedOutGuard], loadComponent: () => import('./features/auth/sign-in').then((m) => m.SignIn) },
      { path: 'sign-up', canActivate: [signedOutGuard], loadComponent: () => import('./features/auth/sign-up').then((m) => m.SignUp) },
      { path: 'confirm-email', loadComponent: () => import('./features/auth/confirm-email').then((m) => m.ConfirmEmail) },
      { path: 'forgot-password', loadComponent: () => import('./features/auth/forgot-password').then((m) => m.ForgotPassword) },
      { path: 'reset-password', loadComponent: () => import('./features/auth/reset-password').then((m) => m.ResetPassword) },
      { path: 'accept-invite', loadComponent: () => import('./features/auth/accept-invite').then((m) => m.AcceptInvite) },
      {
        path: 'select-organization',
        canActivate: [signedInGuard],
        loadComponent: () => import('./features/auth/select-organization').then((m) => m.SelectOrganization),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
