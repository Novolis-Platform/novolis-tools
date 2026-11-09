<!-- novolis-pkg-brand:start -->
[![Novolis](https://raw.githubusercontent.com/Novolis-Platform/.github/main/brand/logo-icon.png)](https://novolis-platform.github.io/.github/novolis-tools/)

[Novolis](https://github.com/Novolis-Platform) · [Docs](https://novolis-platform.github.io/.github/novolis-tools/) · [Source](https://github.com/Novolis-Platform/novolis-tools)
<!-- novolis-pkg-brand:end -->

# Novolis.Tools.CodeQuality.Cli

`novolis-code-quality` reports readability complexity (`NOV2301`) across an entire `.slnx`.

## Install

```powershell
dotnet tool install --global Novolis.Tools.CodeQuality.Cli --add-source https://nuget.pkg.github.com/Novolis-Platform/index.json
```

## Report a solution

```powershell
dotnet run --project d:\novolis\novolis-tools\src\Novolis.Tools.CodeQuality.Cli\Novolis.Tools.CodeQuality.Cli.csproj -p:NovolisUseProjectReferences=true -- report d:\novolis\novolis-governance\build\Novolis.Platform.slnx --out d:\novolis\.tmp\code-quality-report.md
```

```powershell
novolis-code-quality report d:\novolis\novolis-governance\build\Novolis.Platform.slnx --json --out d:\novolis\.tmp\code-quality-report.json
```

Useful flags:

| Flag | Meaning |
|------|---------|
| `--threshold` | Soft threshold for “finding” (default 20) |
| `--top` | How many hottest members to list (default 50) |
| `--degree` | Parallel project loads (default 4) |
| `--filter` | Substring filter on project name/path |
| `--include-tests` | Include `*.Tests` / `*.Unit` projects |
| `--max-projects` | Cap projects scanned (smoke / sampling) |
| `--json` | Emit JSON instead of Markdown |
| `--out` | Write the report to a file (still prints a short summary) |
