import { Component, computed, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { SessionService } from '../../core/session/session.service';

/** Home. Until the organization profile is saved it shows "Finish setting up" instead of the empty dashboard. */
@Component({
  selector: 'sp-dashboard',
  imports: [MatCardModule, MatButtonModule, MatIconModule, RouterLink, TranslatePipe],
  template: `
    <div class="sp-page">
      <div class="sp-page-header">
        <h1>{{ 'dashboard.welcome' | translate: { name: name() } }}</h1>
      </div>
      @if (session.needsOnboarding()) {
        <mat-card appearance="outlined" class="setup" data-testid="finish-setup">
          <mat-card-header>
            <mat-icon mat-card-avatar>rocket_launch</mat-icon>
            <mat-card-title>{{ 'dashboard.finishTitle' | translate }}</mat-card-title>
            <mat-card-subtitle>{{ 'dashboard.finishText' | translate }}</mat-card-subtitle>
          </mat-card-header>
          <mat-card-actions align="end">
            <a mat-flat-button routerLink="/onboarding">{{ 'dashboard.finishButton' | translate }}</a>
          </mat-card-actions>
        </mat-card>
      } @else {
        <mat-card appearance="outlined">
          <mat-card-content>
            <p>{{ 'dashboard.empty' | translate }}</p>
          </mat-card-content>
        </mat-card>
      }
    </div>
  `,
  styles: `.setup { border-color: var(--mat-sys-primary); }`,
})
export class Dashboard {
  protected readonly session = inject(SessionService);
  protected readonly name = computed(() => this.session.organization()?.displayName ?? '');
}
