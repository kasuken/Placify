import { defineConfig, devices } from '@playwright/test';

// Run `npm start` first (or set BASE_URL) — the SWA CLI serves the site and API on :4280.
export default defineConfig({
  testDir: './tests/e2e',
  fullyParallel: true,
  retries: process.env.CI ? 2 : 0,
  // Blazor WebAssembly needs a few seconds to boot (longer for Debug builds).
  expect: { timeout: 60_000 },
  timeout: 120_000,
  reporter: process.env.CI ? 'github' : 'list',
  use: {
    baseURL: process.env.BASE_URL ?? 'http://localhost:4280',
    trace: 'on-first-retry',
  },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
    { name: 'mobile', use: { ...devices['Pixel 7'] } },
  ],
});
