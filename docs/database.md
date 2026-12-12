# Database schema and migrations

EStudy uses SQL Server with EF Core. The source of the current schema is the
mapping registered by `StudyDbContext`; migrations describe how to create or
change that schema. Demo learning content and accounts are separate from schema
creation.

## Initial schema baseline

The architecture refactor replaces the unpublished development migration chain
with one `InitialSchema` migration. This baseline is for a **fresh database**.
The former 57 migrations remain available in Git history at commit
`a0558796b749ebdb74104ef4dfdf6951c32ccc3e`.

An existing development database containing the former migration IDs is not an
upgrade target for this baseline. The migration rejects a nonempty migration
history instead of silently resetting the database or recording unapplied
operations as applied. No automatic data-preserving rebaseline is provided.

If existing local data matters, keep its database and the matching older code
revision until a separate migration plan is prepared. A new database can be
created alongside it by choosing another database name in the connection
string. The refactor itself does not run a database reset or apply migrations.

The baseline includes two initialization operations that were present as custom
SQL in the old chain and are not represented by the EF model snapshot:

- Create the `Learner` Identity role if it does not exist.
- Create the initial active `GlobalScoringThreshold` policy, version 1, with a
  threshold of 80 and ID `86df126a-470f-4d41-9a40-14c5a088ab17`.

The topic catalogue is model-managed seed data and is generated from `HasData`.
Demo accounts, demo courses, self-study materials and media are not seeded by
these schema operations.

### Baseline verification

The original model snapshot at the commit above was compared with the refactored
model through EF Core's relational model differ. The result was **zero schema
change operations**. The generated baseline's compiled `UpOperations` also
matched that model after accounting for the three deliberate SQL operations
(the fresh-database guard and the two required seeds). Canonical manifests
matched for:

| Schema object | Count |
| --- | ---: |
| Tables | 86 |
| Columns | 714 |
| Secondary indexes | 194 |
| Primary keys | 86 |
| Additional unique constraints | 23 |
| Check constraints | 116 |
| Foreign keys | 153 |
| Model-managed topic rows | 8 |

The comparison included column SQL types, nullability, defaults, computed
expressions, collation, index filters, constraint expressions and referential
actions. It ignored declaration order and normalized an omitted scale to zero
only when the explicit SQL type was `decimal(18,0)`. Two completion columns used
those equivalent metadata forms in the old snapshot and current model.

The matching manifest SHA-256 was
`a28a11d9e83adb05bac26aab2f841d5968ef61bec7b29e894b46a53b90b5b7f1`.
These numbers record the baseline verification, not a permanent limit on later
schema changes. SQL was generated and inspected; it was not applied to a SQL
Server instance during this refactor.

## Local tools

Use the SDK selected by `global.json` and the repository-pinned EF CLI:

```bash
dotnet tool restore
dotnet build EStudy.slnx --configuration Release
```

The local tool manifest pins `dotnet-ef` to the same version as the EF packages.
It avoids using an unrelated globally installed version.

## Review schema changes without connecting to a database

The design-time factory constructs the model without opening a SQL connection.
The following commands inspect the model or generate SQL; they do not apply it:

```bash
dotnet ef migrations has-pending-model-changes \
  --project src/EStudy.Infrastructure \
  --startup-project src/EStudy.Api \
  --configuration Release \
  --no-build

dotnet ef migrations script \
  --project src/EStudy.Infrastructure \
  --startup-project src/EStudy.Api \
  --configuration Release \
  --no-build \
  --output schema.sql
```

CI checks for pending model changes after building. A successful model check is
not proof that SQL Server has accepted the script or that existing data can be
upgraded. Applying the script to a disposable SQL Server database is a separate
integration check.

## Add a schema change

Change the domain model and its explicit persistence mapping together, then
generate a migration with a name describing the schema change:

```bash
dotnet ef migrations add AddExampleField \
  --project src/EStudy.Infrastructure \
  --startup-project src/EStudy.Api \
  --output-dir Persistence/Migrations
```

Review `Up`, `Down` and the updated snapshot before committing. Renaming a CLR
type or moving its namespace should preserve physical table, column, key and
index names. Renaming a property is not automatically a safe database-column
rename: review generated drop/add operations and use a deliberate rename when
that is the intended change.

Generated migration filenames retain EF's timestamp prefix. They are the narrow
exception to the ordinary C# rule that the filename equals the top-level type.
Do not hand-edit historical model strings merely to match new application
namespaces.

## Create a fresh development database

Set `ConnectionStrings__StudyDb` to the intended new database before applying a
migration. Credentials belong in environment variables or user secrets.

```bash
dotnet ef database update \
  --project src/EStudy.Infrastructure \
  --startup-project src/EStudy.Api
```

This command creates or changes the configured database; it is intentionally
separate from build, schema inspection and CI checks. Use the explicit local
demo seed command afterward when demo content is wanted:

```bash
bash scripts/demo.sh seed
```

The demo helper selects `Application__Mode=LocalDemo` and the database
`EStudyDemo`. It requires the local SQL Server and `MSSQL_SA_PASSWORD` configured
as described in the main setup guide. The seed command is a deliberate database
write. The helper's `reset` action is destructive and is not part of the
architecture refactor or its verification. Never clear migration history merely
to bypass the fresh-database guard.

## References

- [Managing migrations and preserving custom SQL](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/managing)
- [Design-time model initialization and comparison](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-6.0/breaking-changes#new-snapshot-and-design-time-model-initialization-procedure)
