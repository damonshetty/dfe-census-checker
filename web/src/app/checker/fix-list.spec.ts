import { describe, expect, it } from 'vitest';
import { Issue } from '../core/models';
import { anchorFor, buildFixListCsv, csvCell } from './fix-list';

const issue = (over: Partial<Issue>): Issue => ({
  id: 'r1510-2-UPN',
  ruleId: '1510',
  severity: 'error',
  message: 'UPN invalid (wrong check letter at character 1)',
  row: 2,
  field: 'UPN',
  official: true,
  sourceUrl: 'https://assets.publishing.service.gov.uk/x.xlsx',
  guidanceUrl: 'https://www.gov.uk/guidance/complete-the-school-census/check-your-data',
  ...over,
});

describe('buildFixListCsv', () => {
  it('lists errors then queries with notes only on queries', () => {
    const q = issue({ id: 'r1620Q-3-Surname', ruleId: '1620Q', severity: 'query', field: 'Surname', row: 3, message: 'Please check: duplicate' });
    const csv = buildFixListCsv([issue({})], [q], { 'r1620Q-3-Surname': 'Twins', 'r1510-2-UPN': 'ignored' });
    const lines = csv.trim().split('\r\n');
    expect(lines[0]).toBe('Row,Field,Rule,Type,Message,Explanation note,Guidance');
    expect(lines[1]).toContain('2,UPN,1510,Must fix,');
    expect(lines[1]).not.toContain('ignored');
    expect(lines[2]).toContain(',Check and explain,');
    expect(lines[2]).toContain('Twins');
  });

  it('never contains a UPN-shaped value', () => {
    const csv = buildFixListCsv([issue({})], [], {});
    expect(/[A-Z]\d{11}[A-Z0-9]/.test(csv)).toBe(false);
  });
});

describe('csvCell', () => {
  it('neutralises spreadsheet formulas typed into notes', () => {
    expect(csvCell('=HYPERLINK("x")')).toBe('"\'=HYPERLINK(""x"")"');
    expect(csvCell('+1')).toBe('"\'+1"');
  });

  it('quotes commas and quotes', () => {
    expect(csvCell('a,b')).toBe('"a,b"');
    expect(csvCell('plain')).toBe('plain');
  });
});

describe('anchorFor', () => {
  it('makes a safe element id', () => {
    expect(anchorFor(issue({ id: 'r1620Q-10-Surname' }))).toBe('issue-r1620Q-10-Surname');
    expect(anchorFor(issue({ id: 'FILE-1-<x>' }))).toBe('issue-FILE-1--x-');
  });
});
