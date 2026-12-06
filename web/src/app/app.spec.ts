import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { App } from './app';

describe('App shell', () => {
  it('shows the demo banner and a header without a crown or GOV.UK name', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const el: HTMLElement = fixture.nativeElement;
    expect(el.querySelector('[data-testid=demo-banner]')!.textContent).toContain('Demo, not an official DfE service');
    const header = el.querySelector('header')!;
    expect(header.textContent).not.toMatch(/GOV\.UK/i);
    expect(header.querySelector('svg, img')).toBeNull();
    expect(el.querySelector('a[href="/privacy"]')).not.toBeNull();
    expect(el.querySelector('a[href="/accessibility"]')).not.toBeNull();
  });
});
