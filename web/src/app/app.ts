import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink],
  template: `
    <a href="#main-content" class="govuk-skip-link" (click)="skip($event)">Skip to main content</a>

    <header class="app-header" role="banner">
      <div class="govuk-width-container app-header__container">
        <a routerLink="/" class="app-header__service">Check a school census file</a>
        <span class="app-header__tag">Demo</span>
      </div>
    </header>

    <div class="govuk-width-container">
      <div class="govuk-phase-banner" data-testid="demo-banner">
        <p class="govuk-phase-banner__content">
          <strong class="govuk-tag govuk-phase-banner__content__tag">Demo</strong>
          <span class="govuk-phase-banner__text">
            Demo, not an official DfE service. A portfolio project that uses only synthetic data.
          </span>
        </p>
      </div>
      <main class="govuk-main-wrapper" id="main-content" tabindex="-1" role="main">
        <router-outlet />
      </main>
    </div>

    <footer class="govuk-footer" role="contentinfo">
      <div class="govuk-width-container">
        <div class="govuk-footer__meta">
          <div class="govuk-footer__meta-item govuk-footer__meta-item--grow">
            <h2 class="govuk-visually-hidden">Support links</h2>
            <ul class="govuk-footer__inline-list">
              <li class="govuk-footer__inline-list-item"><a class="govuk-footer__link" routerLink="/privacy">Privacy</a></li>
              <li class="govuk-footer__inline-list-item"><a class="govuk-footer__link" routerLink="/accessibility">Accessibility statement</a></li>
            </ul>
            <p class="govuk-body-s">
              Demo, not an official DfE service. Rule and guidance wording is quoted from GOV.UK and contains public sector information licensed under the
              <a class="govuk-footer__link" href="https://www.nationalarchives.gov.uk/doc/open-government-licence/version/3/" rel="license noopener noreferrer">Open Government Licence v3.0</a>.
            </p>
          </div>
        </div>
      </div>
    </footer>
  `,
})
export class App {
  constructor() {
    // Move focus to the main content after in-app navigation so screen readers announce the new page.
    const router = inject(Router);
    let first = true;
    router.events.pipe(filter((e) => e instanceof NavigationEnd)).subscribe(() => {
      if (first) {
        first = false;
        return;
      }
      setTimeout(() => document.getElementById('main-content')?.focus());
    });
  }

  protected skip(event: Event): void {
    event.preventDefault();
    document.getElementById('main-content')?.focus();
  }
}
