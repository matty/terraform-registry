# AGENTS.md

Private Terraform registry: .NET 10 ASP.NET Core backend + Nuxt 4 static SPA (`TerraformRegistry/web-src`).

## Branching and PRs

- **Branch off `origin/develop` before any work.** `develop` is the trunk; `main` is a stale release branch — never commit to it or base work on it, whatever the session's git status says.
- `develop` is PR-only: rebase merges only, linear history, branch must be up to date, and every review thread (including CodeQL inline alerts) must be resolved. Fix CodeQL findings in code; don't argue them away.
- 8 required checks. Three come from `ci.yaml` (`.NET build, test, coverage`, `Frontend build and audit`, `Docker build and scan`); five from `security.yaml`. If PRs sit BLOCKED with green checks, see whether `security.yaml` was disabled (`gh workflow list --all`) — ask before re-enabling.
- Conventional Commits with scope, lowercase imperative subject: `feat(providers): ...`, `fix(portal): ...`, `chore(deps): ...`. Branch names `feat/`, `fix/`, `chore/`, `test/`, `docs/`.

## Commands

- Restore as CI does (high/critical NuGet advisories fail):
  `dotnet restore -p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=high "-warnaserror:NU1903;NU1904"`
- Single test: `dotnet test TerraformRegistry.Tests --filter "FullyQualifiedName~ClassName.Method"`
- Many tests need Docker (Testcontainers Postgres). `Category!=Integration` does NOT exclude them; skip them with `--filter "FullyQualifiedName!~IntegrationTests&Category!=Integration"`.
- Locally run tests related to the change and let CI run the full suite (~8 min). Run the **full** suite when deleting files (tests reference paths no build file mentions) or adding a migration. Don't run it alongside docker builds/Trivy — it flakes.
- Supply-chain gate: `bash scripts/verification/gates/supply-chain-pinning.sh`
- Frontend: `cd TerraformRegistry/web-src && npm ci && npm run generate`; CI also runs `npm audit --audit-level=high`. npm only — a pnpm/yarn/bun lockfile fails the gate. No ESLint/Prettier/editorconfig: match surrounding style.
- Before blaming code for a build failure, compare `dotnet --list-sdks` with `global.json`. Keep `global.json` a floor (`10.0.100` + `latestMajor`): distro SDKs are 1xx band only.

## Running the app

- `cd TerraformRegistry && dotnet run` → http://localhost:5131 (SQLite + local storage by default).
- Config env vars use prefix `TF_REG_` with `__` nesting (`TF_REG_Sqlite__ConnectionString`). `TF_REG_AUTHORIZATIONTOKEN` is required.
- Port comes from `PORT`/`Port` config; `ASPNETCORE_URLS` and `--urls` are ignored.
- `TerraformRegistry/web/` is generated (gitignored), built by Docker/CI or `build-frontend.ps1`.

## Code conventions

- Log via the `RegistryLog` static helpers (`TerraformRegistry.API/Logging`, cached `LoggerMessage`) — never `logger.LogX` directly. Redact with `SensitiveDataRedactor`.
- Pass explicit `StringComparison` to string operations. No `ConfigureAwait`.
- `ProviderUploadOptions` is a plain singleton, not `AddOptions` — resolve it directly; `IOptions<ProviderUploadOptions>` silently returns defaults. Options bound eagerly in `Program.cs` must be overridden in tests via `ConfigureServices`, not `ConfigureAppConfiguration`.
- A new permission-gated `/api/<x>` route must be added to `AuthenticationMiddleware.ProtectedPathPrefixes` (or live under `/v1`), else portal users get 403. Add it to `PortalSessionPermissionTests.GatedPortalRoutes`.
- A new project's csproj must also be added to the Dockerfile's restore `COPY` lines.
- Icons are bundled client-side only (CSP blocks the Iconify API); new icons may need `icon.clientBundle` entries in `nuxt.config.ts`.

## Migrations (DbUp)

- Separate script sets in `TerraformRegistry.Migrations/Scripts/PostgreSQL/` and `Scripts/SQLite/` with independent numbering. A schema change needs a script in **both**.
- Scripts run in name order and executed scripts must stay a prefix: never rename, reorder or insert below the highest existing number.
- Never destroy data before the replacing write has succeeded (no drop-then-recreate of populated tables).
- For a new PostgreSQL table, extend both `SeedDataAvailableAtCurrentSchemaAsync` and `AssertSeedDataAsync` in `DbUpPostgresqlMigrationTests` — missing entries silently weaken the test.

## Supply chain

- Pinned image digests live in three places that must agree: the Dockerfile/Compose file, `docs/build-inputs.md`, and `scripts/verification/gates/supply-chain-pinning.sh`. Update all three and run the gate.
- GitHub Actions are pinned to a full 40-char SHA with a `# vN` comment.
- Renovate soaks versions 14 days (`minimumReleaseAge`); a `renovate/stability-days: PENDING` check is the gate working — never merge past it. Digest refreshes and security advisories are exempt.
- Don't fix npm advisories with plain `npm audit fix` (pulls unsoaked packages): use `--before=<today-14d> --ignore-scripts`, and bump only the vulnerable package to its lowest fixed release.
