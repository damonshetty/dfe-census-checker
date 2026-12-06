import { Issue } from '../core/models';

/**
 * Builds the fix-list CSV. It holds only row numbers, field names, rule ids, official messages,
 * the user's own notes and guidance links. It never contains pupil identifiers or cell values.
 */
export function buildFixListCsv(errors: Issue[], queries: Issue[], notes: Record<string, string>): string {
  const header = ['Row', 'Field', 'Rule', 'Type', 'Message', 'Explanation note', 'Guidance'];
  const lines = [header];
  for (const issue of [...errors, ...queries]) {
    lines.push([
      issue.row?.toString() ?? '',
      issue.field ?? '',
      issue.ruleId,
      issue.severity === 'error' ? 'Must fix' : 'Check and explain',
      issue.message,
      issue.severity === 'query' ? (notes[issue.id] ?? '').trim() : '',
      issue.guidanceUrl ?? '',
    ]);
  }
  return lines.map((cells) => cells.map(csvCell).join(',')).join('\r\n') + '\r\n';
}

/** Quotes a cell and stops spreadsheet formula injection from user-typed notes. */
export function csvCell(value: string): string {
  let v = value.replace(/\r?\n/g, ' ');
  if (/^[=+\-@\t\r]/.test(v)) v = `'${v}`;
  return /[",']/.test(v) ? `"${v.replace(/"/g, '""')}"` : v;
}

export function anchorFor(issue: Issue): string {
  return `issue-${issue.id}`.replace(/[^A-Za-z0-9_-]/g, '-');
}
