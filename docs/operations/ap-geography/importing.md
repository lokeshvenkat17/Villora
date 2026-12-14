# Importing the AP geography reference (task 1b)

The importer loads the six validated LGD exports into the `geo` schema. It is an operator command, not an API endpoint. It never activates a village, creates a membership or grants a role.

## Where the database lives

The same plain PostgreSQL schema runs everywhere; only the connection string changes.

| Stage | Database | Status |
|---|---|---|
| Local development | PostgreSQL 19 on your Mac: Homebrew `postgresql@19` or Docker Compose ([`infra/compose/compose.yaml`](../../../infra/compose/compose.yaml)) | Working (Homebrew) |
| Automated tests | Throwaway PostgreSQL 19 containers (Testcontainers) in GitHub Actions | Working |
| Closed ₹0 preview | Neon Free PostgreSQL 19 project, per [ADR 0007](../../phase-0/adr/0007-zero-cost-preview-deployment.md) | Not set up |
| Later | Any managed PostgreSQL 19 (AWS RDS/Aurora, Azure Flexible Server, Google Cloud SQL, DigitalOcean, Neon paid) | A future, funded decision |

**Portability.** The schema uses only standard PostgreSQL types (`uuid`, `text`/`varchar`, `integer`, `boolean`, `timestamptz`), plain B-tree and partial indexes, and no extensions or vendor features.

- **Moving databases.** Run `pg_dump` from one server and `pg_restore` into another, or apply migrations to the new server and re-import the same files. Because the source files are kept and imports are deterministic, re-importing rebuilds identical data.
- **Keep the PostgreSQL major version aligned** (19) when moving. A Neon project is fixed to the major version chosen at creation, so create it on 19.
- **Never hard-code a host:** the API reads `ConnectionStrings:Villora` from configuration.

**Size.** Measured on 2026-12-12 after the first promotion: the `geo` tables use **26 MB including indexes** (27,582,464 bytes) and the whole database is **34 MB**. That is about 3% of the 1 GB Neon Free storage limit.

**Version.** PostgreSQL **19** everywhere (owner decision, 2026-12-12; community support to about November 2031). A dump from a newer server may not restore into an older one, so never move data to a lower major version.

## One-time local database setup (owner action)

Pick one option (both are free):

```sh
# A) Containers, which also lets the PostgreSQL integration tests run locally
brew install colima docker docker-compose
colima start
cp infra/compose/.env.example infra/compose/.env     # then set a local-only POSTGRES_PASSWORD
docker compose -f infra/compose/compose.yaml --env-file infra/compose/.env up -d

# B) Native PostgreSQL, without containers
brew install postgresql@19
brew services start postgresql@19
createdb villora
```

`brew services start` makes the server start at every login. To start it only when needed, use `pg_ctl -D "$(brew --prefix)/var/postgresql@19" start` (and `stop`).

Store the connection string in user-secrets, never in a committed file:

```sh
dotnet user-secrets --project services/api/src/Villora.Api set \
  "ConnectionStrings:Villora" "Host=localhost;Port=5432;Database=villora;Username=<user>;Password=<local password>"
```

For a single shell session you can instead export `ConnectionStrings__Villora="Host=localhost;Port=5432;Database=villora;Username=<user>"`; nothing is saved to disk.

## Commands

Run all commands from the repository root. **Use absolute paths**, because `dotnet run` changes the working directory.

```sh
API=services/api/src/Villora.Api
L=$PWD/.local/lgd; R=$L/2026-12-10T10-01-12Z/raw
INPUTS=(--state-code 28
  --state-register "$L/2026-12-10T17-02-07Z/raw/All_Stateof_India_2026-12-10_22-32-07.xlsx"
  --districts "$R/districtofSpecificState2026:12:10:15:31:12:395.xls"
  --subdistricts "$R/subDistrictofSpecificState2026:12:10:15:31:12:481.xls"
  --villages "$R/villageofSpecificState2026:12:10:15:31:14:892.xls"
  --local-bodies "$R/priLbSpecificState2026:12:10:15:31:16:505.xls"
  --village-gp-mapping "$L/2026-12-10T17-04-11Z/raw/villageGramPanchayatMapping2026:12:10:22:34:11:558.xls")

# 1. Validate: no database. Exit 0 means no blocking issues. Prints the fingerprint.
dotnet run --project $API -- geo-import validate "${INPUTS[@]}" --issues "$L/geo-import-issues.csv"

# 2. Create the schema (the only way migrations run; the API never migrates on startup).
dotnet run --project $API -- migrate

# 3. Dry run: applies the change inside a transaction, then rolls it back. Prints the counts and the current head.
dotnet run --project $API -- geo-import dry-run "${INPUTS[@]}"

# 4. Promote exactly what you reviewed. Use --expect-base none for the first import.
dotnet run --project $API -- geo-import promote "${INPUTS[@]}" \
  --expect-base none --expect-fingerprint <fingerprint from step 1> \
  --operator "<your name>" --reason "Initial AP reference from LGD exports of 2026-12-10"
```

Promotion is refused, with no change made, when:

- the files differ from the reviewed fingerprint;
- someone else promoted since your dry run (`stale_base`);
- the snapshot has any blocking issue;
- migrations are pending.

Re-running the same files is a no-op that returns the recorded revision (`already_current`).

## What a promotion does

- **Matching.** Entities are matched by **type + LGD code**. Internal IDs never change, so a renamed, moved or re-versioned village keeps its ID, and anything referencing it is unaffected. Every change is written to `geo.entity_changes` with before and after values.
- **Omissions.** An entity missing from a later full export is marked `present_in_source = false`, never deleted. A village–GP edge missing from a later export is ended (`ended_in_revision_id`), never deleted. Foreign keys use `RESTRICT`, so referenced geography cannot be deleted.
- **Provenance.** Each revision records the six file names, SHA-256 checksums, report titles and generation times, the adapter version, the operator, the reason and a correlation ID.

## Rollback

Promote the earlier set of files again, using the current head as `--expect-base`. This creates a new `reapply` revision that restores the earlier view (absent entities return, ended edges are re-added as new edges). It keeps every revision and change record, and never touches community data.

Do not restore a whole-database backup over newer community writes.

## First local run (2026-12-12)

Run against local PostgreSQL 19.0 with the files listed above.

- `validate`: no blocking issues; fingerprint `e8a6dca6fe7418a8b96e4a9b14f61306f5e98e7a1198b5652aa28409c2bc6f9b`, matching the Python validator.
- `migrate`: applied `20261212125153_AddGeographyReference`.
- `dry-run`, then `promote --expect-base none`: revision `01a26dd7-5b91-7c2f-8869-f34c04380314` (sequence 1, kind `initial`). Promoting again returned `already_current`.
- Rows: 1 state, 28 districts, 688 subdistricts, 17,957 revenue villages, 14,018 local bodies, 20,175 current village–GP edges, 6 source files.
- Integrity queries all returned 0: villages outside state 28, coverage edges to non-GP bodies, GPs whose parent is not an MP.
- Coverage: 17,269 villages map to at least one GP, 688 to none, and the most GPs for one village is 8.

## Not done yet

- Real-PostgreSQL scenarios beyond the first import (malformed batch, reorganisation, rollback) are covered by the synthetic integration tests in CI, not yet rehearsed on real data.
- Publishing beyond the two approved mandals. The database may hold the whole state; the API publishes only `Geography:Publication:SubdistrictCodes` (5400 Narayanavanam, 5406 Nagari). Adding a mandal is an owner decision recorded in the [source register](source-register.md#publication-decision-13-december-2026), then a one-line configuration change.
- Village activation: a separate Administration decision.
