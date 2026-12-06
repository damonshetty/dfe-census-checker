import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, signal, viewChild } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { CensusApiService } from '../core/census-api.service';
import { ApiProblem, Explanation, Issue, ValidationResult } from '../core/models';
import { RULES_FALLBACK, rulesBannerText } from '../core/rules-version';
import { anchorFor, buildFixListCsv } from './fix-list';

type Phase = 'idle' | 'checking' | 'done' | 'failed';

@Component({
  selector: 'app-checker-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NgTemplateOutlet],
  templateUrl: './checker-page.html',
})
export class CheckerPage {
  private readonly api = inject(CensusApiService);
  private readonly fileInput = viewChild<ElementRef<HTMLInputElement>>('fileInput');
  private readonly summary = viewChild<ElementRef<HTMLElement>>('errorSummary');
  private readonly formSummary = viewChild<ElementRef<HTMLElement>>('formErrorSummary');

  protected readonly rules = signal<{ rulesVersion: string; sourceVersion: string; checkedOn: string }>({ ...RULES_FALLBACK });
  protected readonly rulesText = computed(() => rulesBannerText(this.rules()));

  protected readonly phase = signal<Phase>('idle');
  protected readonly status = signal('');
  protected readonly fileError = signal<string | null>(null);
  protected readonly result = signal<ValidationResult | null>(null);
  protected readonly fileName = signal<string | null>(null);
  protected readonly synthetic = signal<{ url: string; name: string } | null>(null);
  protected readonly notes = signal<Record<string, string>>({});
  protected readonly explanations = signal<Record<string, Explanation | ApiProblem | 'loading'>>({});
  protected readonly openExplain = signal<Record<string, boolean>>({});

  protected readonly errors = computed(() => this.result()?.errors ?? []);
  protected readonly queries = computed(() => this.result()?.queries ?? []);
  protected readonly unexplained = computed(() => this.queries().filter((q) => !(this.notes()[q.id] ?? '').trim()).length);
  /** Errors block submission. Queries can be accepted once each has an explanation note. */
  protected readonly ready = computed(() => this.result() !== null && this.errors().length === 0 && this.unexplained() === 0);

  private selected: File | null = null;

  constructor() {
    this.api.rules().subscribe({
      next: (r) => this.rules.set({ rulesVersion: r.rulesVersion, sourceVersion: r.sourceVersion, checkedOn: r.checkedOn }),
      error: () => undefined,
    });
  }

  protected readonly anchorFor = anchorFor;

  protected onFileChange(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selected = input.files?.[0] ?? null;
    this.fileName.set(this.selected?.name ?? null);
    this.fileError.set(null);
  }

  protected check(): void {
    const file = this.selected;
    if (!file) {
      this.showFileError('Select a census CSV file');
      return;
    }
    if (!/\.csv$/i.test(file.name)) {
      this.showFileError('The selected file must be a CSV');
      return;
    }
    if (file.size > 1024 * 1024) {
      this.showFileError('The selected file must be smaller than 1MB');
      return;
    }
    this.run(file);
  }

  protected generate(seedErrors: boolean): void {
    this.status.set('Generating a synthetic file…');
    this.api.synthetic(seedErrors ? 12 : 30, seedErrors).subscribe({
      next: (csv) => {
        const name = seedErrors ? 'synthetic-census-with-errors.csv' : 'synthetic-census-clean.csv';
        const file = new File([csv], name, { type: 'text/csv' });
        const old = this.synthetic();
        if (old) URL.revokeObjectURL(old.url);
        this.synthetic.set({ url: URL.createObjectURL(file), name });
        this.selected = file;
        this.fileName.set(name);
        const input = this.fileInput()?.nativeElement;
        if (input) input.value = '';
        this.run(file);
      },
      error: (p: ApiProblem) => this.showFileError(p.message),
    });
  }

  private run(file: File): void {
    this.fileError.set(null);
    this.result.set(null);
    this.notes.set({});
    this.explanations.set({});
    this.openExplain.set({});
    this.phase.set('checking');
    this.status.set(`Checking ${file.name}…`);
    this.api.validate(file).subscribe({
      next: (r) => {
        this.result.set(r);
        this.phase.set('done');
        this.status.set(this.statusLine(r));
        if (r.errors.length) setTimeout(() => this.summary()?.nativeElement.focus());
      },
      error: (p: ApiProblem) => this.showFileError(p.message),
    });
  }

  private statusLine(r: ValidationResult): string {
    const e = r.errors.length;
    const q = r.queries.length;
    if (!e && !q) return `Check complete: ${r.rowCount} pupil rows, no errors or queries. Ready to submit.`;
    return `Check complete: ${r.rowCount} pupil rows, ${e} ${e === 1 ? 'error' : 'errors'} to fix and ${q} ${q === 1 ? 'query' : 'queries'} to explain.`;
  }

  private showFileError(message: string): void {
    this.phase.set('failed');
    this.fileError.set(message);
    this.status.set(`There is a problem: ${message}`);
    setTimeout(() => this.formSummary()?.nativeElement.focus());
  }

  /** Error summary links move focus to the issue so keyboard and screen reader users land on it. */
  protected focusTarget(event: Event, id: string): void {
    event.preventDefault();
    const el = document.getElementById(id);
    if (!el) return;
    el.scrollIntoView({ block: 'center' });
    el.focus();
  }

  protected setNote(issue: Issue, value: string): void {
    this.notes.update((n) => ({ ...n, [issue.id]: value.slice(0, 500) }));
  }

  protected noteFor(issue: Issue): string {
    return this.notes()[issue.id] ?? '';
  }

  protected toggleExplain(issue: Issue): void {
    const open = !this.openExplain()[issue.id];
    this.openExplain.update((o) => ({ ...o, [issue.id]: open }));
    const key = issue.ruleId + '|' + (issue.field ?? '');
    if (!open || this.explanations()[key]) return;
    this.explanations.update((x) => ({ ...x, [key]: 'loading' }));
    this.api.explain(issue.ruleId, issue.field).subscribe({
      next: (r) => this.explanations.update((x) => ({ ...x, [key]: r })),
      error: (p: ApiProblem) => this.explanations.update((x) => ({ ...x, [key]: p })),
    });
  }

  protected explanationFor(issue: Issue): Explanation | ApiProblem | 'loading' | undefined {
    return this.explanations()[issue.ruleId + '|' + (issue.field ?? '')];
  }

  protected isExplanation(x: unknown): x is Explanation {
    return typeof x === 'object' && x !== null && 'outcome' in x;
  }

  protected downloadFixList(): void {
    const csv = buildFixListCsv(this.errors(), this.queries(), this.notes());
    const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv' }));
    const a = document.createElement('a');
    a.href = url;
    a.download = 'census-fix-list.csv';
    a.click();
    setTimeout(() => URL.revokeObjectURL(url));
    this.status.set('Fix list downloaded: census-fix-list.csv');
  }

  protected issueLabel(issue: Issue): string {
    const where = issue.row ? `Row ${issue.row}` : 'File';
    return issue.field ? `${where}, ${issue.field}` : where;
  }
}
