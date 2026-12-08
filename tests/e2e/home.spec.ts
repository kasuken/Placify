import { expect, test } from '@playwright/test';

test('home page renders the hero and playground', async ({ page }) => {
  await page.goto('/');

  await expect(page.getByRole('heading', { level: 1 })).toContainText('Placeholder images');
  await expect(page.locator('#playground')).toBeVisible();
});

test('playground updates the generated URL', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  const text = page.locator('#playground input[type="text"]').first();

  await text.fill('Hello AI');

  await expect(page.locator('#playground')).toContainText('text=Hello%20AI');
});

test('API returns images in every format', async ({ request }) => {
  for (const [path, type] of [
    ['api/draw/600x400', 'image/png'],
    ['api/draw/600x400.svg', 'image/svg+xml'],
    ['api/draw/600x400.webp', 'image/webp'],
    ['api/draw/600x400.jpg', 'image/jpeg'],
  ]) {
    const response = await request.get(path);
    expect(response.status(), path).toBe(200);
    expect(response.headers()['content-type'], path).toContain(type);
  }
});

test('API rejects invalid sizes with problem details', async ({ request }) => {
  const response = await request.get('api/draw/0x0');

  expect(response.status()).toBe(400);
  expect(response.headers()['content-type']).toContain('application/problem+json');
});

test('llms.txt is served for AI agents', async ({ request }) => {
  const response = await request.get('llms.txt');

  expect(response.ok()).toBeTruthy();
  expect(await response.text()).toContain('/api/draw/');
});
