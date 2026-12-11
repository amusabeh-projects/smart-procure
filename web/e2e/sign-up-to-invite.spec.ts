import { expect, test } from '@playwright/test';
import { linkFromEmail } from './support/mailpit';
import { totp } from './support/totp';

// Phase 3 spec section 11: one run of sign-up to invite, in English and in Arabic, against the real API and Mailpit.

const PASSWORD = 'a long and unusual pass phrase';

for (const lang of ['en', 'ar'] as const) {
  test(`sign-up to a joined teammate (${lang})`, async ({ page, browser }) => {
    const run = `${lang}${Date.now().toString(36)}`;
    const owner = `owner-${run}@example.com`;
    const teammate = `teammate-${run}@example.com`;
    const organization = `Playwright ${run}`;

    // 1. Sign up (switching the interface to Arabic first, where the whole layout turns right-to-left).
    await page.goto('/sign-up');
    if (lang === 'ar') {
      await page.getByTestId('language-toggle').click();
      await expect(page.locator('html')).toHaveAttribute('dir', 'rtl');
      await expect(page.locator('html')).toHaveAttribute('lang', 'ar');
    }
    await page.getByTestId('name').fill('Sara Owner');
    await page.getByTestId('email').fill(owner);
    await page.getByTestId('password').fill(PASSWORD);
    await page.getByTestId('organization').fill(organization);
    await expect(page.getByTestId('slug')).toHaveValue(`playwright-${run}`);
    await expect(page.getByTestId('slug-ok')).toBeVisible();
    await page.getByTestId('sign-up').click();
    await expect(page.getByTestId('sign-up-sent')).toContainText(owner);

    // 2. Confirm the email from the link Mailpit received.
    await page.goto(await linkFromEmail(owner, 'confirm-email'));
    await expect(page.getByTestId('email-confirmed')).toBeVisible();
    await page.getByTestId('to-sign-in').click();

    // 3. Sign in: an owner must set up two-step sign-in, then keeps the recovery codes.
    await page.getByTestId('email').fill(owner);
    await page.getByTestId('password').fill(PASSWORD);
    await page.getByTestId('sign-in').click();
    const secret = (await page.getByTestId('mfa-secret').textContent())!;
    await page.getByTestId('mfa-code').fill(totp(secret));
    await page.getByTestId('mfa-enable').click();
    await expect(page.getByTestId('recovery-codes').locator('li')).toHaveCount(10);
    await page.getByTestId('recovery-done').click();
    await expect(page).toHaveURL(/:4200\/$/);

    // 4. The dashboard asks to finish setting up; the wizard saves the profile, skips to the team step and invites.
    const finish = page.getByTestId('finish-setup');
    await expect(finish).toBeVisible();
    await finish.getByRole('link').click();
    await expect(page.getByTestId('org-name-en')).toHaveValue(organization);
    await page.getByTestId('org-name-ar').fill('منشأة التجربة');
    await page.getByTestId('save-1').click();
    await page.getByTestId('skip-2').click();
    await page.getByTestId('skip-3').click();
    await page.getByTestId('skip-4').click();
    await page.getByTestId('invite-email').fill(teammate);
    await page.getByTestId('invite-name').fill('Omar Teammate');
    await page.getByTestId('role-0').click();
    await page.getByRole('option').first().click();
    await page.getByTestId('send-invite').click();
    await expect(page.getByTestId('invited-count')).toBeVisible();
    await page.getByTestId('finish').click();
    await expect(page).toHaveURL(/\/$/);
    await expect(page.getByTestId('finish-setup')).toHaveCount(0);

    // 5. The teammate opens the invitation in their own browser, chooses a password and lands inside the organization.
    const teammateContext = await browser.newContext();
    await teammateContext.addInitScript((l) => localStorage.setItem('sp.lang', l), lang);
    const teammatePage = await teammateContext.newPage();
    await teammatePage.goto(await linkFromEmail(teammate, 'accept-invite'));
    await expect(teammatePage.locator('html')).toHaveAttribute('dir', lang === 'ar' ? 'rtl' : 'ltr');
    await teammatePage.getByTestId('password').fill(PASSWORD);
    await teammatePage.getByTestId('accept').click();
    await expect(teammatePage).toHaveURL(/\/$/);
    // The organization signed up in Saudi Arabia, so its own language is Arabic and step 1 named it in Arabic.
    await expect(teammatePage.getByTestId('org-switcher')).toContainText('منشأة التجربة');
    await teammateContext.close();

    // 6. The owner sees the teammate as an active member.
    await page.goto('/members');
    await expect(page.getByTestId(`status-${teammate}`)).toHaveText(lang === 'ar' ? 'نشط' : 'Active');
  });
}
