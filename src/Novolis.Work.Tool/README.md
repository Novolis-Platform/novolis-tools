# Novolis.Work.Tool

`novolis-work` — work-item ledger over a whole multi-repo checkout.

## Commands

```powershell
dotnet run --project d:\novolis\novolis-tools\src\Novolis.Work.Tool\Novolis.Work.Tool.csproj -p:NovolisUseProjectReferences=true -- status
dotnet run --project d:\novolis\novolis-tools\src\Novolis.Work.Tool\Novolis.Work.Tool.csproj -p:NovolisUseProjectReferences=true -- open --title "Observe the forest" --slug observe-forest --outcome "Status prints the full matrix."
dotnet run --project d:\novolis\novolis-tools\src\Novolis.Work.Tool\Novolis.Work.Tool.csproj -p:NovolisUseProjectReferences=true -- footprint
dotnet run --project d:\novolis\novolis-tools\src\Novolis.Work.Tool\Novolis.Work.Tool.csproj -p:NovolisUseProjectReferences=true -- receipt --command "novolis-work status" --exit-code 0
```

Ledger files default to `{checkout}/novolis-governance/work`.
