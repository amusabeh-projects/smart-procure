import { Component, OnInit, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { MeMembership } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { SessionService } from '../../core/session/session.service';

/** For a session without an organization: pick one of the memberships, or learn there are none yet. */
@Component({
  selector: 'sp-select-organization',
  imports: [TranslatePipe, MatListModule, MatButtonModule, MatIconModule],
  template: `
    <h1>{{ 'selectOrg.title' | translate }}</h1>
    @if (session.memberships().length) {
      <mat-action-list>
        @for (m of session.memberships(); track m.tenantId) {
          <button mat-list-item type="button" (click)="choose(m)" [disabled]="m.state === 'Suspended'">
            <mat-icon matListItemIcon>apartment</mat-icon>
            <span matListItemTitle>{{ m.name }}</span>
            <span matListItemLine>{{ m.state === 'Suspended' ? ('selectOrg.suspended' | translate) : m.displayName }}</span>
          </button>
        }
      </mat-action-list>
    } @else {
      <p>{{ 'selectOrg.none' | translate }}</p>
    }
    <button mat-button type="button" (click)="signOut()">{{ 'nav.signOut' | translate }}</button>
  `,
  styles: `h1 { font: var(--mat-sys-headline-small); margin-block: 0 16px; }`,
})
export class SelectOrganization implements OnInit {
  protected readonly session = inject(SessionService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  ngOnInit(): Promise<void> {
    return this.session.ensureLoaded();
  }

  protected async choose(membership: MeMembership): Promise<void> {
    await this.auth.switchTenant(membership.tenantId);
    await this.session.reload();
    await this.router.navigateByUrl('/');
  }

  protected signOut(): Promise<void> {
    this.session.clear();
    return this.auth.signOut();
  }
}
