import { defineConfig, devices } from '@playwright/test';

// Starts the .NET API (port 5080) and the Angular dev server (port 4200, proxying /api).
// Set E2E_REUSE=1 to reuse servers you already started.
const reuse = !!process.env['E2E_REUSE'];

export default defineConfig({
  testDir: './e2e',
  fullyParallel: false,
  retries: process.env['CI'] ? 1 : 0,
  reporter: process.env['CI'] ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: { baseURL: 'http://localhost:4200', trace: 'retain-on-failure' },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: [
    {
      command: 'dotnet run --project ../src/CensusChecker.Api --no-launch-profile --urls http://localhost:5080',
      url: 'http://localhost:5080/health',
      reuseExistingServer: reuse,
      timeout: 180_000,
      env: { ASPNETCORE_ENVIRONMENT: 'Development', CENSUS_ANSWERER: 'extractive' },
    },
    {
      command: 'npx ng serve --port 4200',
      url: 'http://localhost:4200',
      reuseExistingServer: reuse,
      timeout: 180_000,
    },
  ],
});
