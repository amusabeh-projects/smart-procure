/** Build-time settings. The API is served from the same origin (`/api`), through the dev proxy locally. */
export const environment = {
  apiBase: '/api/v1',
  /** Cloudflare Turnstile site key. Empty: no CAPTCHA widget (the API skips the check when its secret is empty too). */
  turnstileSiteKey: '',
};
