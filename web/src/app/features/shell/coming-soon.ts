import { Component, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { TranslatePipe } from '@ngx-translate/core';

/** Placeholder for module screens that arrive in later phases. */
@Component({
  selector: 'sp-coming-soon',
  imports: [MatCardModule, TranslatePipe],
  template: `
    <div class="sp-page">
      <mat-card appearance="outlined">
        <mat-card-content>{{ 'comingSoon' | translate }} ({{ module() }})</mat-card-content>
      </mat-card>
    </div>
  `,
})
export class ComingSoon {
  readonly module = input<string>('');
}
