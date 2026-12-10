# Villora API

ASP.NET Core on .NET 10, modular monolith (ADR 0001). See the [setup guide](../../docs/operations/local-setup.md).

```sh
dotnet build Villora.slnx
dotnet test --solution Villora.slnx        # xunit.v3 on Microsoft.Testing.Platform
dotnet format Villora.slnx --verify-no-changes
```

## Layout rules (enforced by `Villora.ArchitectureTests`)

- `Villora.Api` is the composition root. It references every module and owns the single `VilloraDbContext`,
  migrations, the HTTP pipeline, and logging.
- A `Villora.Modules.<Name>` project references only `Villora.SharedKernel`. No module references
  another module, the API, or the PostgreSQL provider.
- `Villora.SharedKernel` may contain only these namespaces and no package/framework references:
  `Ids`, `Time`, `Results`, `Actors`, `Pagination`, `Events`. It is not a `Common` project.
- Module `Domain/` folders must not use EF Core, ASP.NET Core, Npgsql, provider SDKs, or other modules.
- One DbContext. Modules contribute `IEntityTypeConfiguration<T>` classes; `ModuleCatalog` lists the modules.

## Conventions

- Add a package only through `Directory.Packages.props`, then run `dotnet restore --force-evaluate` and commit the
  updated `packages.lock.json` files. CI restores in locked mode.
- Log with `[LoggerMessage]` methods (stable event IDs). Never pass secrets, tokens, phone numbers, or
  full addresses as log arguments; the redactor is a backstop, not permission.
- Errors are RFC 9457 problems with a stable `code`. Add new codes to the contract and tests.
