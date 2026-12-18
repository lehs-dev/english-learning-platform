import { readdirSync, readFileSync } from 'node:fs';
import { preview } from 'vite';
import { chromium } from 'playwright';
import assert from 'node:assert/strict';
import { routes } from '../scripts/routes.mjs';

for (const name of readdirSync('dist/assets').filter(n => n.endsWith('.js'))) {
  const source = readFileSync('dist/assets/' + name, 'utf8');
  assert(
    !/estudyMock|fixture-email-verification|Example-Only-42|__mail|mespeak|X-EStudy-Account|\/api\/v1/.test(
      source
    ),
    name
  );
}
const server = await preview({
  preview: { host: '127.0.0.1', port: 5195, strictPort: true },
});
const browser = await chromium.launch();
try {
  const page = await browser.newPage();
  page.setDefaultTimeout(5000);
  const requests = [];
  await page.route('**/api/**', async route => {
    requests.push(new URL(route.request().url()).pathname);
    await route.fulfill({
      status: 503,
      contentType: 'application/problem+json',
      body: JSON.stringify({
        title: 'API temporarily unavailable',
        status: 503,
        code: 'test.unavailable',
      }),
    });
  });
  await page.goto('http://127.0.0.1:5195/');
  const error = page.getByRole('alert');
  await error.getByRole('button', { name: 'Thử lại' }).click();
  await error.waitFor();
  assert.deepEqual(requests, [
    routes.getCsrfToken.path,
    routes.getCsrfToken.path,
  ]);
  assert.equal(await page.locator('main').count(), 0);
  console.log('Production bundle and unavailable API retry OK');
} finally {
  await browser.close();
  await server.close();
}
