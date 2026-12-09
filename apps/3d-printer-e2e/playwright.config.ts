import { defineConfig } from '@playwright/test'

// The test environment is reached through its public host names, so the browser needs to map them when DNS cannot.
const hostResolverRules = process.env.E2E_HOST_RESOLVER_RULES

export default defineConfig({
  testDir: './tests',
  workers: 1,
  reporter: [['list']],
  use: {
    baseURL: process.env.E2E_BASE_URL ?? 'https://fancy3dbay-qa.dev.local',
    // The cluster certificates come from a private CA.
    ignoreHTTPSErrors: true,
    trace: 'retain-on-failure',
    launchOptions: { args: hostResolverRules ? [`--host-resolver-rules=${hostResolverRules}`] : [] },
  },
})
