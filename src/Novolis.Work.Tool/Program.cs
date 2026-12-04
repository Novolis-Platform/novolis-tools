using System.Text.Json;
using Novolis.IO.Paths;
using Novolis.Workspaces.Ledger;
using Novolis.Workspaces.Ledger.DotNet;
using Novolis.Workspaces.Ledger.Git;

namespace Novolis.Work.Tool;

internal static class Program
{
    static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    static int Main(string[] args)
    {
        if (args.Length is 0 || IsHelp(args[0]))
            return PrintHelp();

        try
        {
            return args[0].ToLowerInvariant() switch
            {
                "status" => Status(args),
                "active" => Active(args),
                "open" => Open(args),
                "footprint" => Footprint(args),
                "impact" => Impact(args),
                "observe" => Observe(args),
                "receipt" => Receipt(args),
                "waive" => Waive(args),
                "close" => Close(args),
                "require-active" => RequireActive(args),
                "record-edit" => RecordEdit(args),
                "require-covered" => RequireCovered(args),
                _ => Fail($"Unknown command '{args[0]}'."),
            };
        }
        catch (Exception ex)
        {
            return Fail(ex.Message);
        }
    }

    static int Status(string[] args)
    {
        var snapshot = Capture(args);
        if (HasFlag(args, "--json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                snapshot.CheckoutRoot,
                snapshot.Matrix.FetchedAt,
                summary = snapshot.Matrix.Summary,
                repos = snapshot.Matrix.Repos.Select(r => new
                {
                    name = r.Repo.RepositoryName,
                    branch = r.Status?.Branch,
                    dirty = r.Status?.Dirty,
                    ahead = r.Status?.Ahead,
                    behind = r.Status?.Behind,
                    sha = r.Status?.LastCommitSha,
                    error = r.Error,
                }),
            }, JsonOptions));
            return 0;
        }

        Console.WriteLine($"checkout {snapshot.CheckoutRoot}");
        Console.WriteLine(
            $"summary  total={snapshot.Matrix.Summary.Total} git={snapshot.Matrix.Summary.Git} dirty={snapshot.Matrix.Summary.Dirty}");
        foreach (var row in snapshot.Matrix.Repos)
        {
            if (row.Error is not null)
            {
                Console.WriteLine($"error    {row.Repo.RepositoryName}  {row.Error}");
                continue;
            }

            var status = row.Status!;
            var dirty = status.Dirty ? "dirty" : "clean";
            Console.WriteLine(
                $"{row.Repo.RepositoryName,-32} {status.Branch,-24} {dirty,-5} {status.LastCommitSha ?? "-"}");
        }

        return 0;
    }

    static int Active(string[] args)
    {
        var ledger = OpenLedger(args);
        var active = ledger.TryGetActive();
        if (active is null)
        {
            Console.Error.WriteLine("No active work item.");
            return 2;
        }

        if (HasFlag(args, "--json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(active, WorkLedgerJson.Options));
            return 0;
        }

        Console.WriteLine($"{active.Id}  {active.Title}");
        Console.WriteLine(active.Outcome);
        return 0;
    }

    static int Open(string[] args)
    {
        var title = GetOption(args, "--title")
            ?? throw new InvalidOperationException("--title is required.");
        var slug = GetOption(args, "--slug")
            ?? Slugify(title);
        var outcome = GetOption(args, "--outcome")
            ?? throw new InvalidOperationException("--outcome is required.");
        var ledger = OpenLedger(args);
        var snapshot = Capture(args);
        var current = ledger.TryGetActive();
        if (current is not null)
        {
            ledger.AppendObservation(
                current.Id,
                "note",
                $"Opening next item; clearing active pointer from {current.Id}.");
            ledger.ClearActive();
        }

        var id = GetOption(args, "--id") ?? ledger.NextId();
        var created = ledger.Create(id, slug, title, outcome, snapshot.CurrentShas);
        ledger.SetActive(created.Id);
        Console.WriteLine($"opened {created.Id} ({created.Slug}) active");
        return 0;
    }

    static int Footprint(string[] args)
    {
        var ledger = OpenLedger(args);
        var active = RequireActiveItem(ledger);
        var snapshot = Capture(args);
        var footprint = snapshot.Footprint(active);
        if (HasFlag(args, "--json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(new { active = active.Id, footprint.ChangedRepos }, JsonOptions));
            return 0;
        }

        Console.WriteLine($"active {active.Id}");
        foreach (var repo in footprint.ChangedRepos)
            Console.WriteLine(repo);
        return 0;
    }

    static int Impact(string[] args)
    {
        var ledger = OpenLedger(args);
        var active = RequireActiveItem(ledger);
        var snapshot = Capture(args);
        var footprint = snapshot.Footprint(active);
        var impact = DotNetForestImpact.Compute(footprint, snapshot.CheckoutRoot);
        if (HasFlag(args, "--json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                active = active.Id,
                footprint = footprint.ChangedRepos,
                impact = impact.Nodes,
            }, JsonOptions));
            return 0;
        }

        Console.WriteLine($"active {active.Id}");
        Console.WriteLine($"footprint {footprint.ChangedRepos.Count}");
        foreach (var node in impact.Nodes)
            Console.WriteLine(node);
        return 0;
    }

    static int Observe(string[] args)
    {
        var text = GetOption(args, "--text")
            ?? throw new InvalidOperationException("--text is required.");
        var kind = GetOption(args, "--kind") ?? "note";
        var repo = GetOption(args, "--repo");
        var ledger = OpenLedger(args);
        var id = GetOption(args, "--id") ?? RequireActiveItem(ledger).Id;
        ledger.AppendObservation(id, kind, text, repo);
        Console.WriteLine($"observed {id}");
        return 0;
    }

    static int Receipt(string[] args)
    {
        var command = GetOption(args, "--command")
            ?? throw new InvalidOperationException("--command is required.");
        var exitText = GetOption(args, "--exit-code") ?? "0";
        if (!int.TryParse(exitText, out var exitCode))
            throw new InvalidOperationException("--exit-code must be an integer.");
        var summary = GetOption(args, "--summary");
        var ledger = OpenLedger(args);
        var id = GetOption(args, "--id") ?? RequireActiveItem(ledger).Id;
        ledger.AppendReceipt(id, command, exitCode, summary);
        Console.WriteLine($"receipt {id} exit={exitCode}");
        return exitCode == 0 ? 0 : 1;
    }

    static int Waive(string[] args)
    {
        var target = GetOption(args, "--target")
            ?? throw new InvalidOperationException("--target is required.");
        var reason = GetOption(args, "--reason")
            ?? throw new InvalidOperationException("--reason is required.");
        var ledger = OpenLedger(args);
        var id = GetOption(args, "--id") ?? RequireActiveItem(ledger).Id;
        ledger.AppendWaive(id, target, reason);
        Console.WriteLine($"waived {id} target={target}");
        return 0;
    }

    static int Close(string[] args)
    {
        var ledger = OpenLedger(args);
        var id = GetOption(args, "--id") ?? RequireActiveItem(ledger).Id;
        ledger.Close(id);
        Console.WriteLine($"closed {id}");
        return 0;
    }

    static int RequireActive(string[] args)
    {
        var ledger = OpenLedger(args);
        var active = ledger.TryGetActive();
        if (active is null)
        {
            Console.Error.WriteLine("No active work item. Open one with novolis-work open.");
            return 2;
        }

        Console.WriteLine(active.Id);
        return 0;
    }

    static int RecordEdit(string[] args)
    {
        var path = GetOption(args, "--path")
            ?? throw new InvalidOperationException("--path is required.");
        var ledger = OpenLedger(args);
        var active = RequireActiveItem(ledger);
        var snapshot = Capture(args);
        var full = Path.GetFullPath(path);
        var repo = snapshot.Matrix.Repos
            .Select(r => r.Repo)
            .FirstOrDefault(r => full.StartsWith(
                Path.GetFullPath(r.Root.FullName).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase)
                || string.Equals(full, Path.GetFullPath(r.Root.FullName), StringComparison.OrdinalIgnoreCase));
        var repoName = repo?.RepositoryName ?? "(unknown)";
        ledger.AppendObservation(active.Id, "edit", full, repoName);
        Console.WriteLine($"edit {active.Id} repo={repoName}");
        return 0;
    }

    static int RequireCovered(string[] args)
    {
        var ledger = OpenLedger(args);
        var active = RequireActiveItem(ledger);
        var snapshot = Capture(args);
        var footprint = snapshot.Footprint(active);
        var impact = DotNetForestImpact.Compute(footprint, snapshot.CheckoutRoot);
        if (WorkLedger.IsImpactCovered(active, impact))
        {
            Console.WriteLine($"covered {active.Id}");
            return 0;
        }

        Console.Error.WriteLine(
            $"Work item {active.Id} has unevaluated impact ({impact.Nodes.Count} nodes). Add a receipt or waive.");
        return 2;
    }

    static WorkLedger OpenLedger(string[] args)
    {
        var root = GetOption(args, "--root");
        var checkout = CheckoutRoot.Resolve(root);
        var ledgerPath = GetOption(args, "--ledger")
            ?? Path.Combine(checkout, "novolis-governance", "work");
        return WorkLedger.Open(ledgerPath);
    }

    static GitForestSnapshot Capture(string[] args) =>
        GitForestSnapshot.Capture(GetOption(args, "--root"));

    static WorkItemDocument RequireActiveItem(WorkLedger ledger) =>
        ledger.TryGetActive()
        ?? throw new InvalidOperationException("No active work item.");

    static int PrintHelp()
    {
        Console.WriteLine(
            """
            novolis-work — work-item ledger over a whole multi-repo checkout

            Commands:
              status              Print the full git forest status matrix
              active              Show the active work item
              open                Create a work item, snapshot SHAs, set active
              footprint           Repos changed since the active item opened
              impact              Downstream packages and repos from the footprint
              observe             Append a note to the active (or --id) item
              receipt             Record a proof command
              waive               Waive an impact target
              close               Close a work item and clear active when matched
              require-active      Exit 2 when no active item (optional check)
              record-edit         Attribute a file path to the active item
              require-covered     Exit 2 when footprint impact is unevaluated (optional)

            Common options:
              --root <path>       Checkout root (default: resolve CheckoutRoot)
              --ledger <path>     Ledger directory (default: {root}/novolis-governance/work)
              --json              JSON output where supported
            """);
        return 0;
    }

    static bool IsHelp(string value) =>
        value is "help" or "--help" or "-h";

    static bool HasFlag(string[] args, string name) =>
        args.Any(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));

    static string? GetOption(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        }

        return null;
    }

    static string Slugify(string title)
    {
        var chars = title.ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray();
        var slug = new string(chars);
        while (slug.Contains("--", StringComparison.Ordinal))
            slug = slug.Replace("--", "-", StringComparison.Ordinal);
        return slug.Trim('-');
    }

    static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}
