# Release

CalVer `YEAR.MAJOR.MINOR.BUILD` via `build/version.json` and merge CI (`github.run_number` as BUILD).

- **Merge to `main`** (package-surface changes) → pack, GitHub Packages, and nuget.org (`merge.yml`), same as library packages
- **GitHub Release** → the same pack and publish again, and the packages are attached to that release (`release.yml`)

See [release policy](https://github.com/Novolis-Platform/novolis-governance/blob/main/docs/release-policy.md).

Consumer float for packages in this repo: **`2027.0.*`**.

## Packages

| Package | Kind |
|---------|------|
| `Novolis.Tools.Cli` | Library (Spectre helpers) |
| `Novolis.Tools.CodeLayout` | Library (SLNX-wide C# layout mapping and repair) |
| `Novolis.Tools.CodeLayout.Cli` | `dotnet tool` (`novolis-code-layout`) |
| `Novolis.Tools.Coverage` | Library (coverage collect / merge) |
| `Novolis.Tools.Coverage.Cli` | `dotnet tool` (`novolis-coverage`) |
| `Novolis.Tools.Docs` | Library |
| `Novolis.Tools.Docs.Cli` | `dotnet tool` (`novolis-docs`) |
| `Novolis.Tools.Sqlite` | Library (depends on `Novolis.Storage.Sqlite`) |
| `Novolis.Tools.Sqlite.Cli` | `dotnet tool` (`novolis-sqlite`) |
| `Novolis.Tools.LiteDb` | Library (depends on `Novolis.Storage.LiteDb`) |
| `Novolis.Tools.LiteDb.Cli` | `dotnet tool` (`novolis-litedb`) |
| `Novolis.Tools.NetworkPath.Cli` | `dotnet tool` (`novolis-network-path`) |
| `Novolis.Tools.SystemMetrics.Cli` | `dotnet tool` (`novolis-system-metrics`) |
