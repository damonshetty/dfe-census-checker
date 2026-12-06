// Fallback text shown until /api/rules answers. Must match data/rules/rules-2026-27.json.
export const RULES_FALLBACK = {
  rulesVersion: '2026-27',
  sourceVersion: 'v1.3',
  checkedOn: '2026-12-06',
} as const;

/** Formats an ISO date (yyyy-mm-dd) as GOV.UK style "6 Dec 2026" without time zone drift. */
export function formatShortDate(iso: string): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso);
  if (!m) return iso;
  const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
  return `${Number(m[3])} ${months[Number(m[2]) - 1]} ${m[1]}`;
}

export function rulesBannerText(info: { rulesVersion: string; sourceVersion: string; checkedOn: string }): string {
  return `${info.rulesVersion} ${info.sourceVersion}, checked ${formatShortDate(info.checkedOn)}`;
}
