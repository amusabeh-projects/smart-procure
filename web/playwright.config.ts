import { defineConfig, devices } from '@playwright/test';

/**
 * End-to-end tests against the real stack: the API on http://localhost:5080 (with SQL Server and Mailpit from
 * docker-compose) must already be running; Playwright starts the Angular dev server, which proxies /api to it.
 *
 *   docker compose up -d && ./scripts/migrate.sh && dotnet run --project src/SmartProcure.API   (repo root)
 *   cd web && npx playwright install chromium && npm run e2e
 */
export default defineConfig({
  testDir: './e2e',
  timeout: 180_000,
  expect: { timeout: 15_000 },
  fullyParallel: false,
  retries: process.env['CI'] ? 1 : 0,
  reporter: process.env['CI'] ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: 'http://localhost:4200',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: {
    command: 'npm start -- --port 4200',
    url: 'http://localhost:4200',
    reuseExistingServer: true,
    timeout: 240_000,
    env: { NG_CLI_ANALYTICS: 'false' },
  },
});
