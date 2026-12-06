import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-accessibility-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="govuk-grid-row">
      <div class="govuk-grid-column-two-thirds">
        <h1 class="govuk-heading-xl">Accessibility statement</h1>
        <p class="govuk-body">This statement applies to the “Check a school census file” demo. It is a portfolio project, not an official DfE service.</p>
        <p class="govuk-body">The demo is built to meet the Web Content Accessibility Guidelines (WCAG) 2.2 at level AA. You should be able to:</p>
        <ul class="govuk-list govuk-list--bullet">
          <li>use every part of it with a keyboard only</li>
          <li>zoom up to 400% without text spilling off the screen</li>
          <li>use it with a screen reader: the check status is announced and the error summary links move focus to each problem</li>
        </ul>

        <h2 class="govuk-heading-m">How it was tested</h2>
        <p class="govuk-body">
          Each build runs automated axe checks on every page and a keyboard-only journey from the error summary to the problem row.
          It uses GOV.UK Frontend components and patterns.
        </p>

        <h2 class="govuk-heading-m">Known limitations</h2>
        <p class="govuk-body">
          The demo has not had an independent accessibility audit or manual testing with a full range of assistive technologies.
          Automated testing does not find every problem.
        </p>

        <h2 class="govuk-heading-m">Preparation of this statement</h2>
        <p class="govuk-body">This statement was prepared on 6 December 2026.</p>
      </div>
    </div>
  `,
})
export class AccessibilityPage {}
