import { BreakpointObserver } from '@angular/cdk/layout';
import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatMenuModule } from '@angular/material/menu';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { map } from 'rxjs';
import { MeMembership } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { LocaleService } from '../../core/i18n/locale.service';
import { SessionService } from '../../core/session/session.service';
import { LanguageToggle } from './language-toggle';
import { NAV } from './nav';

/**
 * The signed-in layout every later screen sits in: top bar (organization switcher, language, account menu) and side
 * navigation built from the organization's enabled modules and the member's permissions.
 */
@Component({
  selector: 'sp-shell-layout',
  imports: [
    RouterOutlet, RouterLink, RouterLinkActive, TranslatePipe, LanguageToggle,
    MatSidenavModule, MatToolbarModule, MatListModule, MatIconModule, MatButtonModule, MatMenuModule, MatDividerModule,
  ],
  template: `
    <mat-sidenav-container class="container">
      <mat-sidenav #nav [mode]="handset() ? 'over' : 'side'" [opened]="!handset()" class="nav">
        <div class="brand">SmartProcure</div>
        <mat-nav-list>
          @for (item of mainItems(); track item.path) {
            <a mat-list-item [routerLink]="item.path" routerLinkActive #rla="routerLinkActive" [activated]="rla.isActive"
               [routerLinkActiveOptions]="{ exact: !!item.exact }" (click)="handset() && nav.close()">
              <mat-icon matListItemIcon>{{ item.icon }}</mat-icon>
              <span matListItemTitle>{{ item.label | translate }}</span>
            </a>
          }
          @if (settingsItems().length) {
            <mat-divider />
            <div mat-subheader>{{ 'nav.settings' | translate }}</div>
            @for (item of settingsItems(); track item.path) {
              <a mat-list-item [routerLink]="item.path" routerLinkActive #rla2="routerLinkActive" [activated]="rla2.isActive"
                 (click)="handset() && nav.close()">
                <mat-icon matListItemIcon>{{ item.icon }}</mat-icon>
                <span matListItemTitle>{{ item.label | translate }}</span>
              </a>
            }
          }
        </mat-nav-list>
      </mat-sidenav>

      <mat-sidenav-content>
        <mat-toolbar class="bar">
          @if (handset()) {
            <button mat-icon-button type="button" (click)="nav.toggle()" [attr.aria-label]="'nav.menu' | translate">
              <mat-icon>menu</mat-icon>
            </button>
          }
          <button mat-button type="button" [matMenuTriggerFor]="orgs" data-testid="org-switcher">
            <mat-icon>apartment</mat-icon>
            <span class="org">{{ organization()?.name }}</span>
            <mat-icon iconPositionEnd>expand_more</mat-icon>
          </button>
          <mat-menu #orgs="matMenu">
            @for (m of session.memberships(); track m.tenantId) {
              <button mat-menu-item type="button" (click)="switchTo(m)" [disabled]="m.isCurrent || m.state === 'Suspended'">
                <mat-icon>{{ m.isCurrent ? 'check' : 'apartment' }}</mat-icon>
                <span>{{ m.name }}</span>
              </button>
            }
          </mat-menu>
          <span class="sp-spacer"></span>
          <sp-language-toggle />
          <button mat-icon-button type="button" [matMenuTriggerFor]="account" [attr.aria-label]="'nav.account' | translate"
                  data-testid="account-menu">
            <mat-icon>account_circle</mat-icon>
          </button>
          <mat-menu #account="matMenu">
            <div class="who">{{ session.me()?.account?.email }}</div>
            <a mat-menu-item routerLink="/account"><mat-icon>person</mat-icon><span>{{ 'nav.myAccount' | translate }}</span></a>
            <button mat-menu-item type="button" (click)="signOut()" data-testid="sign-out">
              <mat-icon>logout</mat-icon><span>{{ 'nav.signOut' | translate }}</span>
            </button>
          </mat-menu>
        </mat-toolbar>

        @switch (organization()?.state) {
          @case ('Grace') { <div class="banner warn" role="status">{{ 'banner.grace' | translate }}</div> }
          @case ('ReadOnly') { <div class="banner error" role="status">{{ 'banner.readOnly' | translate }}</div> }
        }
        <main><router-outlet /></main>
      </mat-sidenav-content>
    </mat-sidenav-container>
  `,
  styles: `
    .container { min-height: 100vh; }
    .nav { inline-size: 248px; border-inline-end: 1px solid var(--mat-sys-outline-variant); }
    .brand { font: var(--mat-sys-title-large); font-weight: 600; color: var(--mat-sys-primary); padding: 20px 16px 8px; }
    .bar { position: sticky; top: 0; z-index: 2; background: var(--mat-sys-surface); border-block-end: 1px solid var(--mat-sys-outline-variant); gap: 4px; }
    .org { max-inline-size: 260px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .who { padding: 8px 16px; color: var(--mat-sys-on-surface-variant); font: var(--mat-sys-body-small); }
    .banner { padding-block: 10px; padding-inline: 24px; }
    .warn { background: var(--mat-sys-tertiary-container); color: var(--mat-sys-on-tertiary-container); }
    .error { background: var(--mat-sys-error-container); color: var(--mat-sys-on-error-container); }
  `,
})
export class ShellLayout {
  protected readonly session = inject(SessionService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly locale = inject(LocaleService);

  protected readonly handset = toSignal(
    inject(BreakpointObserver).observe('(max-width: 900px)').pipe(map((r) => r.matches)),
    { initialValue: false },
  );
  protected readonly organization = this.session.organization;

  private readonly visible = computed(() => {
    const modules = this.session.modules();
    this.session.access();
    return NAV.filter((i) => (!i.module || modules.has(i.module)) && (!i.permission || this.session.has(i.permission)));
  });
  protected readonly mainItems = computed(() => this.visible().filter((i) => i.group === 'main'));
  protected readonly settingsItems = computed(() => this.visible().filter((i) => i.group === 'settings'));

  protected async switchTo(membership: MeMembership): Promise<void> {
    await this.auth.switchTenant(membership.tenantId);
    await this.session.reload();
    await this.router.navigateByUrl('/');
  }

  protected signOut(): Promise<void> {
    this.session.clear();
    return this.auth.signOut();
  }
}
