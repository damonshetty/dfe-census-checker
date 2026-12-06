import { describe, expect, it } from 'vitest';
import { RULES_FALLBACK, formatShortDate, rulesBannerText } from './rules-version';

describe('rules banner', () => {
  it('shows the version and check date', () => {
    expect(rulesBannerText(RULES_FALLBACK)).toBe('2026-27 v1.3, checked 6 Dec 2026');
  });

  it('formats dates without time zone drift', () => {
    expect(formatShortDate('2027-01-01')).toBe('1 Jan 2027');
    expect(formatShortDate('not a date')).toBe('not a date');
  });
});
