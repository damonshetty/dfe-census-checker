// Shapes returned by the CensusChecker API. Issues never carry cell values.
export type Severity = 'error' | 'query';
export type ReturnStatus = 'has_errors' | 'queries_to_explain' | 'ready_to_submit';

export interface Issue {
  id: string;
  ruleId: string;
  severity: Severity;
  message: string;
  row: number | null;
  field: string | null;
  official: boolean;
  sourceUrl: string | null;
  guidanceUrl: string | null;
}

export interface ValidationResult {
  status: ReturnStatus;
  rowCount: number;
  errors: Issue[];
  queries: Issue[];
  rulesVersion: string;
  sourceVersion: string;
  checkedOn: string;
}

export interface Quote {
  documentId: string;
  title: string;
  sourcePath: string;
  quote: string;
}

export interface Explanation {
  outcome: 'answered' | 'refused_weak_evidence' | 'refused_safety' | string;
  ruleId: string | null;
  severity: Severity | null;
  rule: Quote | null;
  guidance: Quote | null;
  nextStep: Quote | null;
  reason: string | null;
  text: string;
}

export interface RulesInfo {
  rulesVersion: string;
  sourceVersion: string;
  checkedOn: string;
  guidanceSnapshot?: string;
}

export interface ApiProblem {
  status: number;
  message: string;
}
