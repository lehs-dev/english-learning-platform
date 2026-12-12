# Working in EStudy

Read `docs/architecture.md` for ownership and `README.md` for executable checks.
The enforced dependency rules are in `architecture-policy.json`.

- Keep business state in Domain and workflow decisions in Application.
- Infrastructure owns framework/SQL/Identity/media adapters. Do not hide a whole
  workflow behind a pass-through Application interface.
- Api may use Infrastructure only in `Program.cs` and `Hosting/` composition.
- Use one C# top-level type per file, with the same filename. EF-generated
  migration/designer pairs have the documented narrow exception.
- Frontend has one entrypoint. Keep feature code in `features`, reusable code in
  `shared`, and app composition in `app`; do not recreate a parallel UI tree.
- Generate wire types from OpenAPI. Preserve routes, JSON members, persisted
  identifiers, error codes, audit actions and lock resources during renames.
- Development seeds and upgrades must not become dependencies of runtime policy.
- Validate meaningful behavior affected by a refactor, including transaction and
  concurrency order. A successful build alone is not a compatibility test.
- Record only checks actually run. Distinguish static/model checks from SQL and
  browser integration checks. Keep docs current rather than appending work logs.
