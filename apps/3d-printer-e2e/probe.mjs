import { chromium } from '@playwright/test'
const rules = process.env.E2E_HOST_RESOLVER_RULES
const b = await chromium.launch({ args: [`--host-resolver-rules=${rules}`] })
const c = await b.newContext({ ignoreHTTPSErrors: true })
const p = await c.newPage()
p.on('requestfailed', r => console.log('FAILED', r.url(), r.failure()?.errorText))
p.on('response', r => console.log(r.status(), r.url()))
try { await p.goto('https://fancy3dbay-qa.dev.local/', { waitUntil: 'commit', timeout: 15000 }) } catch (e) { console.log('goto error', e.message.split('\n')[0]) }
await p.waitForTimeout(4000)
console.log('url', p.url())
await b.close()
