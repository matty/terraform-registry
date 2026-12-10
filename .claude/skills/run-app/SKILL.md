---
name: run-app
description: Launch terraform-registry locally (backend + built SPA) with dev auth bypass to see a UI or API change working in a browser. Use when asked to run, start or screenshot the app.
---

# Run the app locally

Use the scratchpad directory for every temp file below (`$SCRATCH`).

## Backend

```bash
cd TerraformRegistry
ASPNETCORE_ENVIRONMENT=Development \
TF_REG_AUTHORIZATIONTOKEN=local-dev-token \
TF_REG_DevAuthBypass=true \
TF_REG_Sqlite__ConnectionString="Data Source=$SCRATCH/registry.db" \
TF_REG_ModuleStoragePath="$SCRATCH/modules" \
TF_REG_ProviderStoragePath="$SCRATCH/providers" \
dotnet run
```
- Listens on **5131**. Change it with `TF_REG_PORT`; `ASPNETCORE_URLS`/`--urls` are ignored.
- Run it in the background and wait for the `Now listening` line.
- Migrations run on startup. To populate a list view, insert rows straight into the scratch SQLite DB instead of uploading zips.

**Admin pages:** the dev-bypass user (`dev-user-001`) gets the `user` role, which hides the whole Administration nav. To see it, give that user the admin role after the first request has created it:
```bash
sqlite3 "$SCRATCH/registry.db" "INSERT OR IGNORE INTO user_roles (user_id, role_id) SELECT 'dev-user-001', id FROM roles WHERE name='admin';"
```

## Frontend

`nuxt dev` has failed here with `No entry found in rollupOptions.input`. Try it first only if it is quick; otherwise build and serve:
```bash
cd TerraformRegistry/web-src && npm ci && npm run generate
```
Serve `.output/public` from a small static server in `$SCRATCH` that falls back to `index.html` and proxies `/api`, `/v1`, `/.well-known` to `http://localhost:5131`. Do not copy the output into `TerraformRegistry/web/`.

## Look at it

Playwright browsers are cached under `~/.cache/ms-playwright/` (chromium-1217). `npm i playwright-core` in `$SCRATCH` and pass `executablePath` rather than downloading browsers. Take a screenshot, read it, and check the browser console for errors.

Stop the servers you started (by PID) when done.
