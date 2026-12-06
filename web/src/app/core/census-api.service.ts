import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, throwError } from 'rxjs';
import { AppConfigService } from './app-config.service';
import { ApiProblem, Explanation, RulesInfo, ValidationResult } from './models';

@Injectable({ providedIn: 'root' })
export class CensusApiService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(AppConfigService);

  private url(path: string): string {
    return `${this.config.apiBaseUrl()}${path}`;
  }

  rules(): Observable<RulesInfo> {
    return this.http.get<RulesInfo>(this.url('/api/rules'));
  }

  validate(file: File): Observable<ValidationResult> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.http.post<ValidationResult>(this.url('/api/validate'), form).pipe(catchError(toProblem));
  }

  explain(ruleId: string, field: string | null): Observable<Explanation> {
    // Only the rule id and field name are sent: never row contents.
    return this.http.post<Explanation>(this.url('/api/explain'), { ruleId, field }).pipe(catchError(toProblem));
  }

  synthetic(pupils: number, seedErrors: boolean): Observable<string> {
    return this.http
      .get(this.url(`/api/synthetic?pupils=${pupils}&seedErrors=${seedErrors}`), { responseType: 'text' })
      .pipe(catchError(toProblem));
  }
}

function toProblem(err: HttpErrorResponse): Observable<never> {
  const problem: ApiProblem = { status: err.status, message: messageFor(err) };
  return throwError(() => problem);
}

function messageFor(err: HttpErrorResponse): string {
  const detail = typeof err.error === 'object' && err.error && 'error' in err.error ? String(err.error.error) : null;
  switch (err.status) {
    case 0:
      return 'The checking service is not available. Try again later.';
    case 400:
      return detail ?? 'The selected file could not be read. Check it is a CSV file with the expected columns.';
    case 413:
      return 'The selected file must be smaller than 1MB';
    case 415:
      return 'The selected file must be a CSV';
    case 429:
      return 'Too many checks. Wait a minute and try again.';
    default:
      return 'Something went wrong. Try again later.';
  }
}
