# Release

CalVer `YEAR.MAJOR.MINOR.BUILD` via `build/version.json` and merge CI (`github.run_number` as BUILD).

- **Merge to `main`** (package-surface changes) → pack and GitHub Packages (`merge.yml`)
- **nuget.org** → `release.yml`. The trusted-publishing policy for this repo names that file, so `NuGet/login` cannot run from `merge.yml`. A successful merge that packed packages starts this push. A GitHub Release packs again, pushes both feeds, and attaches the packages to the release.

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
| `Novolis.Cad.Cli` | `dotnet tool` (`novolis-cad`) |
