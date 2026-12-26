import { expect, test } from '@playwright/test';
import { loginAs } from './auth';

const SCREENSHOT_DIR = '../../.local/playwright/screenshots';

// readyText only shows up once the module rendered its data from the 'default' seed (Invoices loads nothing until a month is picked).
// Mortgage comes last: its list opens the only seeded mortgage when the load finishes, even after the user has left
// the module (StrictMode loads twice in dev), which would pull the page back from the next module.
const MODULES = [
  { path: 'investments', label: 'Investments', readyText: 'Savings account' },
  { path: 'degiro', label: 'Degiro', readyText: /Example Bank SA/i },
  { path: 'invoices', label: 'Invoices', readyText: 'Process Invoice' },
  { path: 'mortgage', label: 'Mortgage', readyText: 'Current Balance' },
] as const;

// One page for all modules: the SWA emulator serves the Vite dev bundle slowly (~12 s per full load),
// so the app loads once and the modules are switched through the top bar like a user would.
test('every module opens with the default seed', async ({ page }) => {
  test.setTimeout(90_000);
  await loginAs(page);
  await page.goto(`/${MODULES[0].path}`);

  for (const [index, module] of MODULES.entries()) {
    await test.step(module.label, async () => {
      if (index > 0) {
        await page.getByRole('button', { name: 'Modules' }).click();
        await page.getByRole('button', { name: module.label, exact: true }).click();
      }

      await expect(page).toHaveURL(new RegExp(`/${module.path}`));
      await expect.soft(page.getByText(module.readyText).first()).toBeVisible({ timeout: 20_000 });
      await expect.soft(page.getByRole('alert')).toHaveCount(0);
      await page.screenshot({ path: `${SCREENSHOT_DIR}/${module.path}.png`, fullPage: true });
    });
  }
});
