import AxeBuilder from '@axe-core/playwright';
import { Page, expect, test } from '@playwright/test';

const axe = async (page: Page) => {
  const results = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa']).analyze();
  expect(results.violations.map((v) => `${v.id}: ${v.nodes.length}`)).toEqual([]);
};

/** Presses Tab until the focused element matches, like a keyboard-only user. */
const tabTo = async (page: Page, matches: (el: Element) => boolean, max = 40) => {
  for (let i = 0; i < max; i++) {
    await page.keyboard.press('Tab');
    if (await page.evaluate(`(${matches.toString()})(document.activeElement)`)) return;
  }
  throw new Error('Could not reach the element by keyboard');
};

test('home page has no axe violations and shows the demo and rules banners', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Check a school census file');
  await expect(page.getByTestId('demo-banner')).toContainText('Demo, not an official DfE service');
  await expect(page.getByTestId('rules-banner')).toContainText('2026-27 v1.3, checked 6 Dec 2026');
  await expect(page.locator('header')).not.toContainText('GOV.UK');
  await axe(page);
});

test('privacy and accessibility pages have no axe violations', async ({ page }) => {
  for (const path of ['/privacy', '/accessibility']) {
    await page.goto(path);
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    await axe(page);
  }
});

test('keyboard only: generate a file, then follow the error summary to the row', async ({ page }) => {
  await page.goto('/');
  await tabTo(page, (el) => el.textContent?.trim() === 'Generate a synthetic file with errors');
  await page.keyboard.press('Enter');

  const summary = page.getByTestId('error-summary');
  await expect(summary).toBeFocused();
  await expect(page.getByRole('status')).toContainText('errors to fix');

  await page.keyboard.press('Tab');
  const first = summary.getByRole('link').first();
  await expect(first).toBeFocused();
  const href = await first.getAttribute('href');
  expect(href).toMatch(/^#issue-r\d+Q?-\d+-/);
  await page.keyboard.press('Enter');

  const target = page.locator(href!);
  await expect(target).toBeFocused();
  await expect(target).toBeInViewport();
  await expect(target).toContainText(/Row \d+/);
  await axe(page);
});

test('the empty submit shows a GOV.UK error linked to the file input', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('button', { name: 'Check file' }).click();
  const link = page.locator('.govuk-error-summary a');
  await expect(link).toHaveText('Select a census CSV file');
  await link.click();
  await expect(page.locator('#census-file')).toBeFocused();
  await axe(page);
});

test('uploading a clean synthetic file is ready to submit', async ({ page, request }) => {
  const csv = await (await request.get('http://localhost:5080/api/synthetic?pupils=25&seedErrors=false')).text();
  await page.goto('/');
  await page.getByLabel('Upload a census CSV file').setInputFiles({ name: 'clean.csv', mimeType: 'text/csv', buffer: Buffer.from(csv) });
  await page.getByRole('button', { name: 'Check file' }).click();
  await expect(page.getByTestId('ready-panel')).toContainText('Ready to submit');
  await expect(page.getByRole('status')).toContainText('Ready to submit');
});

test('queries can be accepted with a note, and explanations quote the rule', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('button', { name: 'Generate a synthetic file with errors' }).click();
  await expect(page.getByTestId('not-ready')).toBeVisible();

  const firstError = page.locator('.app-issue').first();
  await firstError.getByRole('button', { name: /Explain this/ }).click();
  await expect(firstError.locator('.app-explanation')).toContainText('The rule says');
  await expect(firstError.locator('.app-explanation a').first()).toHaveAttribute('href', /^https:\/\/(assets\.publishing\.service\.gov\.uk|www\.gov\.uk)\//);

  const note = page.getByLabel(/Explanation note for Row/).first();
  await note.fill('Twins with the same date of birth');
  await expect(page.getByText('Explained')).toBeVisible();

  const download = page.waitForEvent('download');
  await page.getByRole('button', { name: 'Download fix list (CSV)' }).click();
  const file = await download;
  expect(file.suggestedFilename()).toBe('census-fix-list.csv');
  const text = await (await file.createReadStream()).toArray().then((c) => Buffer.concat(c).toString('utf8'));
  expect(text).toContain('Twins with the same date of birth');
  expect(text).not.toMatch(/[A-Z]\d{11}[A-Z0-9]/);
  await axe(page);
});
