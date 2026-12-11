import { Component } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { LanguageToggle } from './language-toggle';

/** Sign-in, sign-up and the email-link pages: one centered card. */
@Component({
  selector: 'sp-public-layout',
  imports: [RouterOutlet, RouterLink, LanguageToggle],
  template: `
    <header class="top">
      <a routerLink="/" class="brand">SmartProcure</a>
      <sp-language-toggle />
    </header>
    <main class="card"><router-outlet /></main>
  `,
  styles: `
    :host { display: block; min-height: 100vh; }
    .top { display: flex; justify-content: space-between; align-items: center; padding-block: 12px; padding-inline: 24px; }
    .brand { font: var(--mat-sys-title-large); color: var(--mat-sys-primary); text-decoration: none; font-weight: 600; }
    .card {
      max-inline-size: 480px; margin-inline: auto; margin-block: 24px 48px; padding: 32px;
      background: var(--mat-sys-surface); border-radius: 16px; box-shadow: var(--mat-sys-level1);
    }
    @media (max-width: 560px) { .card { margin-inline: 12px; padding: 20px; } }
  `,
})
export class PublicLayout {}
