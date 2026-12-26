import { expect, type Locator, type Page } from '@playwright/test';

export const TEST_USER_ID = 'test-user-id';

/** Signs in through the SWA CLI emulator form; module roles then come from the Api for this user id. */
export async function loginAs(page: Page, userId = TEST_USER_ID) {
  // Redirecting to /.auth/me instead of the app saves a full load of the Vite dev bundle per test.
  await page.goto('/.auth/login/github?post_login_redirect_uri=/.auth/me');
  const userIdInput = page.locator('#userId');
  // The emulator script fills a random id when ready; typing before that would be overwritten.
  await expect(userIdInput).not.toHaveValue('');

  await typeIntoEmulator(userIdInput, userId);
  await typeIntoEmulator(page.locator('#userDetails'), `${userId}@example.com`);
  await page.locator('#submit').click();
  await page.waitForURL('**/.auth/me');

  const me = await (await page.request.get('/.auth/me')).json();
  expect(me.clientPrincipal?.userId).toBe(userId);
}

// The emulator stores a field on keyup and builds the auth cookie from that store, so fill() alone is not enough.
async function typeIntoEmulator(input: Locator, value: string) {
  await input.fill(value);
  await input.press('End');
}
