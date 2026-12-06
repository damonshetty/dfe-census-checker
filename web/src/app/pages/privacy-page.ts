import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-privacy-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="govuk-grid-row">
      <div class="govuk-grid-column-two-thirds">
        <h1 class="govuk-heading-xl">Privacy</h1>
        <p class="govuk-body-l">This is a demo built as a portfolio project. It is not an official Department for Education service.</p>

        <h2 class="govuk-heading-m">Use synthetic data only</h2>
        <p class="govuk-body">Do not upload real pupil data. Use the “Generate a synthetic file” buttons, which create made-up pupils with obviously fake UPNs.</p>

        <h2 class="govuk-heading-m">What happens to a file you upload</h2>
        <ul class="govuk-list govuk-list--bullet">
          <li>The file is sent to the checking service over HTTPS and checked in memory.</li>
          <li>It is not saved to disk, a database or any storage, and it is discarded when the check finishes.</li>
          <li>Results list row numbers, field names and rule messages. They do not repeat your cell values.</li>
          <li>Logs record only counts (for example rows, errors and queries), never row contents.</li>
          <li>Explanation notes you type stay in your browser. They are only included in the fix list if you download it.</li>
        </ul>

        <h2 class="govuk-heading-m">The “Explain this” feature</h2>
        <p class="govuk-body">
          Explanations quote the published rule and GOV.UK guidance word for word, with a link, or say that no supporting guidance was found.
          Only the rule number and field name are sent. Any UPNs, names or dates in a question are masked before any text reaches an AI step.
          By default the demo uses no external AI service at all.
        </p>

        <h2 class="govuk-heading-m">Cookies and tracking</h2>
        <p class="govuk-body">This demo sets no cookies and uses no analytics or tracking.</p>

        <h2 class="govuk-heading-m">Hosting</h2>
        <p class="govuk-body">The pages are static files. The checking service runs in a UK data centre. Hosting providers may keep standard request logs (such as IP address and time) for security.</p>
      </div>
    </div>
  `,
})
export class PrivacyPage {}
