---
name: new-migration
description: Add a DbUp schema migration to terraform-registry - creates matching PostgreSQL and SQLite scripts and extends the data-loss migration test. Use whenever a schema change is needed.
---

# Add a migration

Describe the change in `$ARGUMENTS` (e.g. "add last_used_at to api_keys").

1. Find the next number **per dialect** - they are numbered independently and already diverge:
   ```bash
   ls TerraformRegistry.Migrations/Scripts/PostgreSQL | tail -3
   ls TerraformRegistry.Migrations/Scripts/SQLite | tail -3
   ```
   Use highest + 1 in each folder. Never fill a gap, renumber, rename or edit an existing script: DbUp requires already-executed scripts to remain a prefix.

2. Create `NNN_<snake_case_name>.sql` in **both** folders with the same name suffix. Scripts are picked up by the `Scripts/**/*.sql` embedded-resource glob; no csproj edit needed.

3. Write expand-style SQL:
   - Prefer `ADD COLUMN` / `CREATE TABLE IF NOT EXISTS` / `CREATE INDEX IF NOT EXISTS`.
   - When a table must be rebuilt (common in SQLite): create the new table, copy rows, verify, *then* drop the old one. Never drop or delete before the replacing write succeeded.
   - Keep the column types and defaults consistent with the dialect's existing scripts.

4. For any new PostgreSQL table, extend **both** `SeedDataAvailableAtCurrentSchemaAsync` and `AssertSeedDataAsync` in `TerraformRegistry.Tests/DbUpPostgresqlMigrationTests.cs`. Seeds are guarded by `TableExistsAsync`, so forgetting this does not fail; it silently stops covering the table.

5. Update the repositories that read/write the changed tables: `TerraformRegistry.PostgreSQL/` and the SQLite implementations in `TerraformRegistry/Services/`.

6. Verify with the full suite (needs Docker):
   ```bash
   dotnet test TerraformRegistry.Tests -c Release
   ```
   At minimum `DbUpPostgresqlMigrationTests`, `DbUpIncrementalMigrationTests` and `MigrationAcceptanceMatrixTests` must pass.
