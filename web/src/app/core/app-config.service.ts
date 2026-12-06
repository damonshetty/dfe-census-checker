import { Injectable, signal } from '@angular/core';

export interface RuntimeConfig {
  /** Base URL of the API, e.g. https://example.azurewebsites.net. Empty means same origin (dev proxy). */
  apiBaseUrl: string;
}

/** Loads /config.json at start-up so Cloudflare Pages can point at the API without a rebuild. */
@Injectable({ providedIn: 'root' })
export class AppConfigService {
  private readonly config = signal<RuntimeConfig>({ apiBaseUrl: '' });
  readonly apiBaseUrl = () => this.config().apiBaseUrl.replace(/\/+$/, '');

  async load(fetcher: typeof fetch = fetch): Promise<void> {
    try {
      const res = await fetcher('config.json', { cache: 'no-store' });
      if (!res.ok) return;
      const body = (await res.json()) as Partial<RuntimeConfig>;
      if (typeof body.apiBaseUrl === 'string' && (body.apiBaseUrl === '' || /^https?:\/\//.test(body.apiBaseUrl))) {
        this.config.set({ apiBaseUrl: body.apiBaseUrl });
      }
    } catch {
      // Keep the same-origin default.
    }
  }
}
