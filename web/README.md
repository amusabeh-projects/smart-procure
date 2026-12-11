# SmartProcure web

Angular 22 (standalone components, signals, zoneless), Angular Material 3, ngx-translate (English and Arabic, right-to-left).

## Run

The API must be running on http://localhost:5080 (see the root README). Then:

```bash
cd web
npm install
npm start            # http://localhost:4200, proxies /api to the API
```

Emails (confirmation, reset, invitations) arrive in Mailpit: http://localhost:8025. Their links point to http://localhost:4200.

## Test

```bash
npm test                          # unit tests (Vitest): AuthService, the auth interceptor, guards, translations
npx playwright install chromium   # once
npm run e2e                       # sign-up to invite, in English and Arabic, against the running API and Mailpit
```

## Layout

| Folder | What |
|---|---|
| `core/auth` | `AuthService` (access token in a signal, refresh 60 s before expiry and once on a 401, one refresh at a time), interceptor, guards, `*hasPermission` |
| `core/session` | `/me` and `/me/permissions`: memberships, permissions, modules, wizard progress |
| `core/i18n` | `LocaleService` (language, `dir`), `en.ts` / `ar.ts` (same keys; a test checks), Accept-Language interceptor |
| `core/errors` | Problem-details codes → translated messages; toast interceptor (`SKIP_ERROR_TOAST` for inline errors) |
| `features/shell` | Public layout, signed-in layout (organization switcher, language, account menu, navigation from modules and permissions) |
| `features/auth` | Sign-in with MFA, sign-up, confirm email, forgot/reset password, accept invitation, choose organization |
| `features/onboarding` | The five-step setup wizard |
| `features/members` | Members, invitations, roles and scopes |
| `features/account` | Name, language, password, two-step sign-in, devices |

## Rules

- Tokens never go to localStorage or sessionStorage. The refresh token is an HttpOnly cookie; the access token lives in memory.
- Every string goes through `translate`, with the key in both `en.ts` and `ar.ts`. Use CSS logical properties
  (`margin-inline-start`, `padding-block`…), never left/right, so Arabic mirrors without extra rules.
- `*hasPermission` and the guards only hide what a member cannot use; the API checks every call.
- Forms that show their own errors pass `SKIP_ERROR_TOAST`; error codes map to `errors.<code>` translations.
- Add `data-testid` to anything the Playwright journey touches.
