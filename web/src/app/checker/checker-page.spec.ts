import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { ValidationResult } from '../core/models';
import { CheckerPage } from './checker-page';

const result = (over: Partial<ValidationResult> = {}): ValidationResult => ({
  status: 'has_errors',
  rowCount: 12,
  rulesVersion: '2026-27',
  sourceVersion: 'v1.3',
  checkedOn: '2026-12-06',
  errors: [
    { id: 'r1510-2-UPN', ruleId: '1510', severity: 'error', message: 'UPN invalid (wrong check letter at character 1)', row: 2, field: 'UPN', official: true, sourceUrl: 'https://assets.publishing.service.gov.uk/x.xlsx', guidanceUrl: null },
  ],
  queries: [
    { id: 'r1620Q-9-Surname', ruleId: '1620Q', severity: 'query', message: 'Please check: duplicate pupil records', row: 9, field: 'Surname', official: true, sourceUrl: null, guidanceUrl: null },
  ],
  ...over,
});

describe('CheckerPage', () => {
  let fixture: ComponentFixture<CheckerPage>;
  let http: HttpTestingController;
  let el: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    fixture = TestBed.createComponent(CheckerPage);
    http = TestBed.inject(HttpTestingController);
    el = fixture.nativeElement;
    http.expectOne('/api/rules').flush({ rulesVersion: '2026-27', sourceVersion: 'v1.3', checkedOn: '2026-12-06' });
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  const choose = async (name = 'census.csv', body = 'Term\n') => {
    const input = el.querySelector<HTMLInputElement>('#census-file')!;
    Object.defineProperty(input, 'files', { value: [new File([body], name, { type: 'text/csv' })], configurable: true });
    input.dispatchEvent(new Event('change'));
  };

  const submit = async () => {
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();
  };

  it('shows the rules version banner and a labelled file input', () => {
    expect(el.querySelector('[data-testid=rules-banner]')!.textContent).toContain('2026-27 v1.3, checked 6 Dec 2026');
    expect(el.querySelector('label[for=census-file]')!.textContent).toContain('Upload a census CSV file');
    expect(el.querySelector('[role=status]')!.getAttribute('aria-live')).toBe('polite');
  });

  it('shows a GOV.UK error when no file is chosen', async () => {
    await submit();
    const summary = el.querySelector('.govuk-error-summary')!;
    expect(summary.textContent).toContain('Select a census CSV file');
    expect(summary.querySelector('a')!.getAttribute('href')).toBe('#census-file');
    expect(el.querySelector('.govuk-form-group--error')).not.toBeNull();
  });

  it('rejects files that are not CSV before uploading', async () => {
    await choose('census.xlsx');
    await submit();
    expect(el.textContent).toContain('The selected file must be a CSV');
  });

  it('links each error summary item to its row and field', async () => {
    await choose();
    await submit();
    http.expectOne('/api/validate').flush(result());
    await fixture.whenStable();
    const link = el.querySelector<HTMLAnchorElement>('[data-testid=error-summary] a')!;
    expect(link.textContent).toContain('Row 2, UPN');
    expect(link.getAttribute('href')).toBe('#issue-r1510-2-UPN');
    expect(el.querySelector('#issue-r1510-2-UPN')).not.toBeNull();
    expect(el.querySelector('[role=status]')!.textContent).toContain('1 error to fix and 1 query to explain');
    expect(el.querySelector('[data-testid=not-ready]')).not.toBeNull();
  });

  it('is ready to submit only when there are no errors and every query has a note', async () => {
    await choose();
    await submit();
    http.expectOne('/api/validate').flush(result({ status: 'queries_to_explain', errors: [] }));
    await fixture.whenStable();
    expect(el.querySelector('[data-testid=ready-panel]')).toBeNull();
    const note = el.querySelector<HTMLTextAreaElement>('#note-r1620Q-9-Surname')!;
    note.value = 'Twins with the same birthday';
    note.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(el.querySelector('[data-testid=ready-panel]')!.textContent).toContain('Ready to submit');
  });

  it('sends only the rule id and field when explaining', async () => {
    await choose();
    await submit();
    http.expectOne('/api/validate').flush(result());
    await fixture.whenStable();
    el.querySelector<HTMLButtonElement>('[data-testid="issue-r1510-2-UPN"] .app-explain')!.click();
    const req = http.expectOne('/api/explain');
    expect(req.request.body).toEqual({ ruleId: '1510', field: 'UPN' });
    req.flush({
      outcome: 'answered', ruleId: '1510', severity: 'error', reason: null, text: '',
      rule: { documentId: 'rule-1510', title: 'rule 1510', sourcePath: 'https://assets.publishing.service.gov.uk/x.xlsx', quote: 'UPN invalid (wrong check letter at character 1)' },
      guidance: null, nextStep: null,
    });
    await fixture.whenStable();
    expect(el.querySelector('.app-explanation')!.textContent).toContain('The rule says');
  });

  it('shows the API message when the upload is too large', async () => {
    await choose();
    await submit();
    http.expectOne('/api/validate').flush({}, { status: 413, statusText: 'Too large' });
    await fixture.whenStable();
    expect(el.querySelector('.govuk-error-summary')!.textContent).toContain('smaller than 1MB');
  });
});
