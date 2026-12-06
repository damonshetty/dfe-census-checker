import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { AppConfigService } from './app-config.service';

const fakeFetch = (body: unknown, ok = true) => (async () => ({ ok, json: async () => body }) as Response) as unknown as typeof fetch;

describe('AppConfigService', () => {
  it('reads apiBaseUrl and trims the trailing slash', async () => {
    const svc = TestBed.inject(AppConfigService);
    await svc.load(fakeFetch({ apiBaseUrl: 'https://api.example.test/' }));
    expect(svc.apiBaseUrl()).toBe('https://api.example.test');
  });

  it('ignores non-http values', async () => {
    const svc = TestBed.inject(AppConfigService);
    await svc.load(fakeFetch({ apiBaseUrl: 'javascript:alert(1)' }));
    expect(svc.apiBaseUrl()).toBe('');
  });

  it('keeps the default when config.json is missing', async () => {
    const svc = TestBed.inject(AppConfigService);
    await svc.load(fakeFetch({}, false));
    expect(svc.apiBaseUrl()).toBe('');
  });
});
