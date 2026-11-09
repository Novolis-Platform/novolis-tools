# Novolis.Tools.Clockify.Cli

`novolis-clockify` is an agent-friendly Clockify CLI (not an MCP). It talks to the
Clockify REST API with an API key and emits stable JSON when `--json` is set.

## Install

```powershell
dotnet tool install --global Novolis.Tools.Clockify.Cli --prerelease
```

Or run from source:

```powershell
dotnet run --project d:\novolis\novolis-tools\src\Novolis.Tools.Clockify.Cli\Novolis.Tools.Clockify.Cli.csproj -- --help
```

## Auth

| Source | Name |
| --- | --- |
| Option | `--api-key` |
| Env | `CLOCKIFY_API_KEY` |
| Workspace option | `--workspace` |
| Workspace env | `CLOCKIFY_WORKSPACE_ID` |
| Base URL option | `--base-url` |
| Base URL env | `CLOCKIFY_BASE_URL` (default `https://api.clockify.me/api/v1`) |

## Agent workflow

```powershell
$env:CLOCKIFY_API_KEY = "<key>"
novolis-clockify commands --json
novolis-clockify doctor --json
novolis-clockify whoami --json
novolis-clockify projects list --json
novolis-clockify timer start --description "Ship review" --project <projectId> --json
novolis-clockify timer status --json
novolis-clockify timer stop --json
novolis-clockify entries list --start 2026-11-01T00:00:00Z --end 2026-11-09T00:00:00Z --json
```

Success payloads are `{ "ok": true, "data": ... }`. Failures go to stderr as
`{ "ok": false, "error": "...", "message": "..." }` with non-zero exit codes
(`2` = usage/auth, `1` = API/network).

Destructive deletes require `--yes`.
