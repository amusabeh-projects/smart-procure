import { Dir } from '@angular/cdk/bidi';
import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { LocaleService } from './core/i18n/locale.service';

@Component({
  selector: 'sp-root',
  imports: [RouterOutlet, Dir],
  // [dir] gives Material components (menus, form fields, sidenav) the current direction, and updates it live.
  template: `<div class="sp-root" [dir]="locale.dir()"><router-outlet /></div>`,
  styles: `.sp-root { min-height: 100vh; }`,
})
export class App {
  protected readonly locale = inject(LocaleService);
}
