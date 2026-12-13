import { Component, ElementRef, OnDestroy, OnInit, inject, output } from '@angular/core';
import { environment } from '../../../environments/environment';

interface TurnstileApi {
  render(element: HTMLElement, options: { sitekey: string; callback: (token: string) => void; 'expired-callback': () => void }): string;
  remove(id: string): void;
}

declare global {
  interface Window {
    turnstile?: TurnstileApi;
  }
}

/** Cloudflare Turnstile (spec section 8). Renders nothing when no site key is configured (local development). */
@Component({ selector: 'sp-turnstile', template: '' })
export class Turnstile implements OnInit, OnDestroy {
  readonly token = output<string | null>();
  private readonly host = inject(ElementRef<HTMLElement>);
  private widgetId: string | null = null;

  static get enabled(): boolean {
    return environment.turnstileSiteKey.length > 0;
  }

  async ngOnInit(): Promise<void> {
    if (!Turnstile.enabled) return;
    await loadScript();
    this.widgetId = window.turnstile!.render(this.host.nativeElement, {
      sitekey: environment.turnstileSiteKey,
      callback: (token) => this.token.emit(token),
      'expired-callback': () => this.token.emit(null),
    });
  }

  ngOnDestroy(): void {
    if (this.widgetId && window.turnstile) window.turnstile.remove(this.widgetId);
  }
}

let loading: Promise<void> | null = null;

function loadScript(): Promise<void> {
  loading ??= new Promise<void>((resolve, reject) => {
    const script = document.createElement('script');
    script.src = 'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit';
    script.async = true;
    script.onload = () => resolve();
    script.onerror = () => reject(new Error('Turnstile failed to load'));
    document.head.appendChild(script);
  });
  return loading;
}
