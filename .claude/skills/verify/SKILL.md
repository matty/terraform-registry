---
name: verify
description: Verify a change in terraform-registry before pushing or opening a PR - picks targeted .NET, frontend and supply-chain checks from what the diff touches. Use before claiming work is done.
---

# Verify a change

Work out what changed against the base, then run only the checks that apply. CI runs the full suite on the PR.

1. Scope the diff:
   ```bash
   git fetch -q origin && git diff --name-status origin/develop...HEAD && git status --short
   ```

2. **Any `*.cs` / `*.csproj` / `*.sql` change** - restore as CI does, then build:
   ```bash
   dotnet restore -p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=high "-warnaserror:NU1903;NU1904"
   dotnet build --no-restore -c Release
   ```
   Restore "Access to the path ... is denied": check `find ~/.nuget/packages -maxdepth 1 ! -user "$USER"` before blaming the code.

3. **Tests** - run the test classes covering the touched code:
   ```bash
   dotnet test TerraformRegistry.Tests -c Release --no-build --filter "FullyQualifiedName~<ClassName>"
   ```
   Run the **full suite** (`dotnet test TerraformRegistry.Tests -c Release`) instead when the diff:
   - deletes or renames files (`D`/`R` in name-status) - also grep `TerraformRegistry.Tests` for the removed paths/filenames;
   - adds a migration script;
   - touches `Program.cs`, `Startup/`, or `Middleware/`.
   Integration tests need Docker. Don't run tests while docker builds or Trivy are running; rerun a failing suite alone before treating failures as real.

4. **Dockerfile, Compose, `.github/workflows/`, `docs/build-inputs.md`, or `web-src/package*.json`**:
   ```bash
   bash scripts/verification/gates/supply-chain-pinning.sh
   ```

5. **`TerraformRegistry/web-src/` change**:
   ```bash
   cd TerraformRegistry/web-src && npm ci && npm audit --audit-level=high && npm run generate
   ```
   For visible UI changes, also use the `run-app` skill to load the page, screenshot it and read the console.

6. **`scripts/verification/` change** - run that script's `test-*.sh` sibling.

7. Report each check run with its pass/fail result, and list the checks skipped and why. Never claim a check passed without its output.
