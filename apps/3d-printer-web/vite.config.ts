import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // Mirrors the ingress, which routes /api to the api service on the same host.
    proxy: { '/api': 'http://localhost:8080' },
  },
  test: {
    // happy-dom ships a FormData and File that its own fetch serializes; jsdom's do not mix with Node's fetch.
    environment: 'happy-dom',
    setupFiles: ['./src/test/setup.ts'],
    coverage: {
      provider: 'v8',
      reporter: ['text-summary', 'json-summary'],
      include: ['src/**/*.{ts,tsx}'],
      // Generated types and test helpers are not application code.
      exclude: ['src/api/schema.d.ts', 'src/test/**', 'src/**/*.test.{ts,tsx}'],
    },
  },
})
