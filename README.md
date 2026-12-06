# Check a school census file (demo)

**Demo, not an official DfE service.** A portfolio project that checks a *synthetic* school census CSV against 15 rules from the published
[2026 to 2027 school census validation rules v1.3](https://assets.publishing.service.gov.uk/media/6ac3bd161ef3e896de97939b/2026-2027_School_Census_Validations_v1.3.xlsx)
(checked 6 Dec 2026). It works like COLLECT: **errors** block the return, **queries** can be accepted with an explanation note.

- **API**: ASP.NET Core (.NET 8) minimal API. It validates uploads in memory and never stores or logs row contents.
- **Web**: Angular 22 using standalone components, signals, OnPush and `@if`/`@for`, styled with GOV.UK Frontend (Arial, no crown and no GOV.UK name). It has file upload with an `aria-live` status, a GOV.UK error summary that links to each row and field, "Must fix" and "Check and explain" sections, query notes, a fix-list CSV download, a synthetic file generator, and privacy and accessibility statement pages.
- **Explain (RAG)**: "Explain this" quotes the rule wording, a GOV.UK guidance passage and the next step word for word, each with a link, or refuses. UPNs, names and dates are masked before any AI step. It runs free by default (extractive mode, no API key).
- **MCP server**: tools `validate_file`, `explain_error`, `search_guidance` and `ask_guidance` over stdio, for Copilot, Claude or another MCP client.

## Job criteria it shows (DfE 490997, Senior Software Developer C# .NET and Angular)

| Criterion | Where to look |
| --- | --- |
| C# .NET with Angular, HTML, CSS, JavaScript | `src/` (.NET 8 API and libraries), `web/` (Angular, TypeScript, SCSS, GOV.UK Frontend) |
| User-focused services | GOV.UK journey: upload → check → fix or explain → ready to submit. Accessible error summary, keyboard journey, plain English |
| TDD, CI/CD, GitHub, OOD/SOLID, patterns | xUnit `[Theory]` fixtures per rule, Angular unit tests, Playwright + axe, eval gate, GitHub Actions. Rules as data with generic checks (strategy), interfaces `ICensusValidator`, `IQuoteSelector`, `IAzureChatClient` |
| RESTful APIs, loosely coupled | API, MCP server and Angular app are three clients of the same Core and Rag libraries |
| Web security | CSV-only uploads with a 1 MB cap, in-memory processing, CORS allow-list, per-IP rate limits, CSP and security headers, no secrets in git, masking before AI, prompt-injection tests on questions and CSV cells, CSV formula-injection guard on the fix list |
| Sharing knowledge | This README, `DEPLOY.md`, rule-to-source fixtures (`tests/CensusChecker.Tests/Fixtures/rules/*/README.md`), MCP tools |

## Run it locally

Needs the .NET 8 SDK and Node 24 (or 22.22+).

```bash
# API on http://localhost:5080
dotnet run --project src/CensusChecker.Api

# Web on http://localhost:4200 (proxies /api to :5080)
cd web && npm ci && npm start
```

Open http://localhost:4200 and choose **Generate a synthetic file with errors**. Sample files are in `data/samples/`.

MCP server (stdio): `dotnet run --project src/CensusChecker.Mcp`. Example client config:

```json
{ "mcpServers": { "census-checker": { "command": "dotnet", "args": ["run", "--project", "src/CensusChecker.Mcp"] } } }
```

## Run with Docker

Needs [Docker Desktop](https://www.docker.com/products/docker-desktop/) (Windows, Mac or Linux).

```bash
docker compose up --build
```

Open http://localhost:8080 and choose **Generate a synthetic file with errors**. The browser talks to the site on port 8080; nginx proxies `/api` and `/health` to the API container (also published at http://localhost:5080). `web/public/config.json` already uses an empty `apiBaseUrl`, so requests stay same-origin.

The first build downloads the .NET and Node images and can take several minutes. Later starts are much faster. Stop with Ctrl+C, or `docker compose down`.

This does not replace the local .NET and Node flow above, which is still what the tests and CI use.

## Tests

```bash
dotnet test                                                     # 184 xUnit tests (rules, UPN, CSV, privacy, explain, API)
dotnet test --filter Category=RuleCoverage                      # every rule has fixtures, a test and an official source URL
dotnet run --project eval/CensusChecker.Eval -- --gate \
  --mcp src/CensusChecker.Mcp/bin/Debug/net8.0/CensusChecker.Mcp.dll  # eval gate: 40 golden, refusal, red-team, explain, validation and MCP cases
cd web && npm test                                              # 18 Angular unit tests (Vitest)
cd web && npx playwright install chromium && npm run e2e        # 6 Playwright tests with axe, including a keyboard-only journey
```

CI (`.github/workflows/ci.yml`) runs all of these on every push. It has no deploy step.

## How the rules work

- `data/rules/rules-2026-27.json` holds the official rule number, message and check text, copied word for word from the xlsx. It is never edited by hand.
- `data/rules/checks-2026-27.json` binds each rule to a generic check (for example `allowedValues`, `upnCheckLetter`, `duplicateComposite`). The parameters are copied from the official text, or a `paramsSource` names the official document they come from (for example UPN Guide 1.2 Annex A for the check-letter formula, which the spreadsheet cuts off).
- Tests fail if any rule lacks a binding, a fixture that fires, a fixture that passes, or a source URL.
- The published spring dates differ between rule 100 (reference date 2027-01-14) and rule 1880 (entry date 2027-01-21). Both are kept exactly as published.

**Simplifications.** Real census returns are CBDS XML files from a school MIS, loaded into COLLECT. This demo uses a flat CSV with 11 columns and 15 of the published rules (school-level and pupil-level basics, UPN, sex, dates of birth and entry, duplicates, and the spring "recent entrants" query). It is not a complete or authoritative validator.

## Data and privacy

- Use **synthetic data only**. Generated UPNs have valid check letters but use pseudo LA code 001 and establishment 0000 (for example `D001000026001`), and names look like "Pupil 001".
- Uploads are processed in memory and discarded. Nothing is written to disk or a database. Logs hold only counts. A test fails if row contents reach the logs.
- Results and the fix list hold row numbers, field names, rule messages and your notes. They never contain cell values.
- "Explain this" sends only the rule number and field name. Free-text questions are masked (`[UPN]`, `[NAME]`, `[DATE]`) before any AI step. A test fails if a UPN pattern reaches the prompt payload.
- The Azure OpenAI mode (`CENSUS_ANSWERER=azure`) is off by default and has no client wired in. Extractive mode needs no key and costs nothing.
- No cookies, analytics or tracking.

Guidance and rule wording: see [DATA-CREDITS.md](DATA-CREDITS.md) (Open Government Licence v3.0).
