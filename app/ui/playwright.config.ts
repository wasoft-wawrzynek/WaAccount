import { defineConfig, devices } from '@playwright/test';

// Runs against the local stack started by app/local-stack/dev-up.ps1; the SWA emulator on 4280 serves the UI and the login.
const localDir = '../../.local/playwright';

export default defineConfig({
  testDir: './e2e',
  outputDir: `${localDir}/test-results`,
  reporter: [['list'], ['html', { outputFolder: `${localDir}/report`, open: 'never' }]],
  use: {
    baseURL: 'http://localhost:4280',
    locale: 'en-US',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
});
