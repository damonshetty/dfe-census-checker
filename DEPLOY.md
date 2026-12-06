# Deploy (manual, not done yet)

Nothing here has been run. Deployment waits until Damon signs in to **Azure**, **Cloudflare** and **GitHub**. CI never deploys.
No secrets are needed: the default extractive answerer uses no API key. Never commit keys, publish profiles or `.env` files.

Layout: Angular static site on **Cloudflare Pages** → API on **Azure App Service F1 (Free, Linux)** in a **new** resource group in **UK South**.

## 1. API on Azure App Service F1

Uses the Azure CLI (`az`) from a PC or Azure Cloud Shell. Pick a globally unique app name, for example `dfe-census-checker-ds`.

```bash
az login
az account set --subscription "Azure subscription 1"

RG=rg-dfe-census-checker-uk-south
PLAN=plan-dfe-census-checker
APP=dfe-census-checker-ds        # must be unique across azurewebsites.net

az group create --name $RG --location uksouth
az appservice plan create --resource-group $RG --name $PLAN --location uksouth --sku F1 --is-linux
az webapp create --resource-group $RG --plan $PLAN --name $APP --runtime "DOTNETCORE:8.0"
az webapp update --resource-group $RG --name $APP --https-only true

# CORS origin = the Cloudflare Pages URL from step 2 (add a custom domain later if you use one)
az webapp config appsettings set --resource-group $RG --name $APP --settings \
  ASPNETCORE_ENVIRONMENT=Production \
  CENSUS_ANSWERER=extractive \
  Cors__AllowedOrigins=https://dfe-census-checker.pages.dev

# Build and deploy from the repo root
dotnet publish src/CensusChecker.Api -c Release -o publish
(cd publish && zip -r ../api.zip .)
az webapp deploy --resource-group $RG --name $APP --src-path api.zip --type zip

curl https://$APP.azurewebsites.net/health
# {"status":"ok","rulesVersion":"2026-27","sourceVersion":"v1.3"}
```

Notes:
- F1 is free. It has 60 CPU minutes a day and no Always On, so the first request after idle is slow. That is fine for a demo.
- The Azure free trial is expected to end around 26 Dec 2026. After that, the subscription must be upgraded to pay-as-you-go to keep running. F1 itself still costs nothing.
- The rules and guidance JSON ship inside the publish folder (`data/`), so no storage account is needed.
- App Service sets forwarded headers, so the per-IP rate limits see the client IP.
- To remove everything later: `az group delete --name rg-dfe-census-checker-uk-south`.

## 2. Web on Cloudflare Pages

1. Set the API URL in `web/public/config.json` (this is not a secret):
   ```json
   { "apiBaseUrl": "https://dfe-census-checker-ds.azurewebsites.net" }
   ```
2. Optionally tighten `connect-src` in `web/public/_headers` from `https://*.azurewebsites.net` to the exact API host.
3. Build and upload with Wrangler (direct upload, free plan):
   ```bash
   cd web
   npm ci && npx ng build
   npx wrangler login
   npx wrangler pages project create dfe-census-checker --production-branch main
   npx wrangler pages deploy dist/web/browser --project-name dfe-census-checker
   ```
   Or connect the private GitHub repo in the Cloudflare dashboard (Workers & Pages → Create → Pages → Connect to Git). Use root directory `web`, build command `npx ng build`, output directory `dist/web/browser`, and environment variable `NODE_VERSION=24`.
4. If the Pages URL differs from `https://dfe-census-checker.pages.dev`, update `Cors__AllowedOrigins` on the App Service (step 1).

`_redirects` sends deep links (`/privacy`, `/accessibility`) to the Angular app. `_headers` adds the CSP and security headers.

## 3. Check after deploy

- Open the Pages URL, choose **Generate a synthetic file with errors**, and confirm the error summary, "Explain this" and the fix-list download work.
- Run the Playwright suite against it if needed: set `baseURL` in `web/playwright.config.ts` and `E2E_REUSE=1`.
- Confirm `https://<app>.azurewebsites.net/api/rules` returns JSON. A browser request from any other origin should be blocked by CORS.

## Sign-ins needed

| Service | Why |
| --- | --- |
| GitHub (`damonshetty`) | The repo is private. Needed for the Cloudflare Git integration, if used |
| Azure (`Azure subscription 1`) | Create the resource group, F1 plan and web app in UK South |
| Cloudflare | Create the Pages project and deploy |
