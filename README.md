# app-lockte

## Branching workflow

- `main` — production-ready code. Only updated by merging `develop` (releases) or `hotfix/*`.
- `develop` — integration branch. Default target for pull requests.
- `feature/<name>` — new work, branched from `develop`, merged back via PR.
- `fix/<name>` — non-urgent bug fixes, branched from `develop`.
- `hotfix/<name>` — urgent production fixes, branched from `main`, merged into both `main` and `develop`.

```bash
git switch develop
git pull
git switch -c feature/my-change
# ...commit...
git push -u origin feature/my-change
# open a PR into develop
```

## Development

Needs the .NET 10 SDK and a PostgreSQL 17 server (ADR 0006) — the shared dev one is a container on the Ubuntu VM,
reached through an SSH tunnel: `ssh -N -L 15432:127.0.0.1:5432 <user>@<vm>` (see `~/lockte-pg-test` there).

```bash
dotnet tool restore
dotnet build Lockte.slnx
dotnet test Lockte.slnx                       # each run creates and drops its own lockte_tests_* database
dotnet run --project src/Lockte.Web           # migrates the database on start, then http://localhost:5175
dotnet run --project src/Lockte.Web -- reset-admin   # create the admin account / reset its password (temporary)
dotnet run --project src/Lockte.Web -- seed-users    # create user01–user18 with their programs (ADR 0005); existing users untouched
```

- Tests use the server in env var `LOCKTE_TEST_PG` (a connection string without `Database=`), default
  `Host=localhost;Port=15432;Username=lockte` (password from `PGPASSWORD`/`.pgpass` or add `Password=` to the env var).
  The login needs to create databases. Keep credentials out of git (env var for tests, `dotnet user-secrets` for
  `ConnectionStrings:Lockte` when running the app, e.g. `Host=localhost;Port=15432;Database=lockte_dev;Username=lockte;Password=…`).
- Servers: `deploy/docker/README.md` (install/update with docker compose), move from SQL Server: `deploy/docker/cutover-checklist.md`.
- Connection string: `ConnectionStrings:Lockte`; idle logout: `Auth:IdleTimeoutMinutes` (default 30).
- New migration: `dotnet ef migrations add <Name> -p src/Lockte.Web -c AccountsDbContext -o Accounts/Migrations` (or `-c AuditDbContext -o Audit/Migrations`);
  module องค์กร: `dotnet ef migrations add <Name> -p src/Lockte.Org -s src/Lockte.Org -c OrgDbContext -o Data/Migrations`.
  module พนักงานและค่าแรง: `dotnet ef migrations add <Name> -p src/Lockte.Hr -s src/Lockte.Hr -c HrDbContext -o Data/Migrations`.

### Solution layout (ADR 0002)

| Project | What |
|---|---|
| `src/Lockte.Web` | Blazor Server host: login, user management (`Accounts/`), change history (`Audit/`, schema `audit`), legacy menu (`Menus/`), pages |
| `src/Lockte.SharedKernel` | Non-business shared code: audit columns + rowversion convention, concurrency conflict (`Persistence/`) |
| `src/Lockte.Org` | module องค์กร, schema `org`: ฝ่าย, แผนก, กะ, หัวหน้ากะ — others read via `OrgDirectory`, SCR-05 writes via `OrgRegistry`; migrations in `Data/Migrations` (`-p src/Lockte.Org -c OrgDbContext`) |
| `src/Lockte.Hr` | module พนักงานและค่าแรง, schema `hr` |
| `src/Lockte.Sales` | module ขายและส่งของ, schema `sales`: so far only the minimal ทะเบียนลูกค้า (รหัส + ชื่อ) the employee program needs |
| `src/Lockte.Migration` | เครื่องมือย้ายข้อมูล — console run on a PC, reads a copy of the `.accdb` (see below) |
| `tests/Lockte.Web.Tests` | Tests through the services, on LocalDB |

### เครื่องมือย้ายข้อมูล (data migration, #47)

Runs on a Windows PC with Microsoft 365 / Access Runtime (64-bit ACE OLE DB 16.0), never on the server (ADR 0001).
The database must exist and be migrated first (start the web app on it once). Each run **deletes** the master data
of `org`, `hr` and `sales` and loads it again from a copy of the file (the file itself is not changed), through the
modules' registries, with no change history:

```
dotnet run --project src/Lockte.Migration -- --source "<copy of พนักงาน.accdb>" --connection "<connection string>"
    --confirm <database name> --out <report folder> [--map code-map.csv]
```

A run is not one transaction: if it stops halfway, run it again (it starts by deleting everything).
`--confirm` must repeat the database name of the connection string (env `LOCKTE_MIGRATION_SQL` can hold the connection
instead). The report folder gets `dq-exceptions.csv` (rows not loaded as they are, by DQ-x / NF-06), `row-counts.csv`
(legacy rows = not migrated by design + DQ + loaded, and loaded = rows in the database) and `code-map-used.csv`
(what every department / customer / shift value became). Edit that file and pass it back as `--map` to give
departments, customers or shifts other codes or names (columns `kind,legacy,code,name,prefix`). The reports hold real
names — keep them out of git. Tests build a fake `.accdb` (`FakeLegacyFile`) with fictional data.

#### ข้อมูลหลักของ ผลผลิตและORDER (#107)

`--program order --source "<copy of ผลผลิตและORDER.accdb>"` loads the master data of that file into the **same database,
after the employee program's run** (it needs the แผนก and the employee register that run loaded). It deletes and loads again
สินค้า with its lists (ประเภท, ชนิดเบรก, รุ่น, กลุ่มสินค้า), แม่พิมพ์ and เครื่องจักร; ลูกค้า and เขตการขาย are filled in place by
code (a customer the employee program loaded for งานรับจ้างผลิต is updated, not created twice; one that is no longer in the
file stays and is reported). Run the employee program's migration again and it deletes the customers — run this one again after.
Besides the three files above the report folder gets `source-info.csv` (the file's name, size and last write, the time the
copy was read) and `employee-match.csv` (T-EMPO and พนักงานขาย codes matched to the HR register: codes only, no names).
Decisions go in the code map and the run is repeated: `department,<name in the file>,<รหัสแผนก>` (machines and molds),
`customer,<รหัส>,,#<n>` (a code twice with different values, Q-08: the n-th of its rows in the file — or the right row's name),
`production-employee,<T-EMPO.ID>,<รหัสพนักงาน HR or ->[,#<n>]` and
`sales-representative,<T-เซล.ID>,<รหัสพนักงาน HR or ->`. The map in the repo may hold codes and decisions only — no person or
customer names.

Every table follows the convention in `SharedKernel/Persistence`:

- Module DbContexts derive from `ModuleDbContext` (own schema, audit conventions, rowversion mismatch → `ConcurrencyConflictException`,
  whose message is shown to the user). Entities implement `IAudited` (CreatedBy/At, UpdatedBy/At, RowVersion).
- `AuditInterceptor` stamps those columns and writes ประวัติการแก้ไข (`audit.History`) column by column, in the same save.
  In the model, give tables/columns their Thai name with `HasAuditName(...)`, give each entity its `BusinessKey` (required by `IAudited`)
  so history shows รหัสรายการ (e.g. รหัสพนักงาน), mark system-written columns `IsBookkeeping()` and sensitive ones `IsSecret()`.
- Batch jobs / calculations: do the row writes inside `AuditScope.SuppressRowChanges()` and record one
  `context.AddHistoryEvent(action, parameters, rowCount)` instead. The data-migration tool uses the same scope with no event.
- The `audit` schema is migrated first (`LockteDatabase.MigrateAsync`); add each module's context there once it has migrations.
