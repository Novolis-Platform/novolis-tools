namespace Novolis.Tools.Clockify.Cli;

/// <summary>Stable command catalog emitted by <c>novolis-clockify commands</c>.</summary>
internal static class CommandsCatalog
{
    public static IReadOnlyList<CommandSpec> All { get; } =
    [
        new(
            "commands",
            "List every command with args/options for agents.",
            "novolis-clockify commands [--json]",
            [],
            ["--json"],
            Mutates: false),
        new(
            "doctor",
            "Verify API key, base URL, and workspace resolution.",
            "novolis-clockify doctor [--json]",
            [],
            ["--api-key", "--base-url", "--workspace", "--json"],
            Mutates: false),
        new(
            "whoami",
            "Show the authenticated Clockify user.",
            "novolis-clockify whoami [--json]",
            [],
            ["--api-key", "--base-url", "--json"],
            Mutates: false),
        new(
            "workspaces list",
            "List workspaces for the API key.",
            "novolis-clockify workspaces list [--json]",
            [],
            ["--api-key", "--base-url", "--json"],
            Mutates: false),
        new(
            "workspaces get",
            "Get one workspace by id (default: resolved workspace).",
            "novolis-clockify workspaces get [--id <workspaceId>] [--json]",
            [],
            ["--id", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: false),
        new(
            "projects list",
            "List projects in the workspace.",
            "novolis-clockify projects list [--name <text>] [--archived true|false] [--page N] [--page-size N] [--json]",
            [],
            ["--name", "--archived", "--page", "--page-size", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: false),
        new(
            "projects get",
            "Get one project by id.",
            "novolis-clockify projects get <projectId> [--json]",
            ["projectId"],
            ["--workspace", "--api-key", "--base-url", "--json"],
            Mutates: false),
        new(
            "projects create",
            "Create a project.",
            "novolis-clockify projects create --name <name> [--client-id <id>] [--billable] [--public] [--color #RRGGBB] [--note <text>] [--json]",
            [],
            ["--name", "--client-id", "--billable", "--public", "--color", "--note", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: true),
        new(
            "clients list",
            "List clients (customers) in the workspace.",
            "novolis-clockify clients list [--archived true|false] [--page N] [--page-size N] [--json]",
            [],
            ["--archived", "--page", "--page-size", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: false),
        new(
            "clients create",
            "Create a client (customer).",
            "novolis-clockify clients create --name <name> [--email <email>] [--note <text>] [--address <text>] [--json]",
            [],
            ["--name", "--email", "--note", "--address", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: true),
        new(
            "tags list",
            "List tags in the workspace.",
            "novolis-clockify tags list [--archived true|false] [--page N] [--page-size N] [--json]",
            [],
            ["--archived", "--page", "--page-size", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: false),
        new(
            "tags create",
            "Create a tag.",
            "novolis-clockify tags create --name <name> [--json]",
            [],
            ["--name", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: true),
        new(
            "entries list",
            "List time entries for the authenticated user.",
            "novolis-clockify entries list [--start <iso>] [--end <iso>] [--project <id>] [--description <text>] [--in-progress] [--hydrated] [--page N] [--page-size N] [--json]",
            [],
            ["--start", "--end", "--project", "--task", "--tag", "--description", "--in-progress", "--hydrated", "--page", "--page-size", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: false),
        new(
            "entries get",
            "Get one time entry by id.",
            "novolis-clockify entries get <entryId> [--hydrated] [--json]",
            ["entryId"],
            ["--hydrated", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: false),
        new(
            "entries create",
            "Create a completed time entry (requires --end) or a running timer (omit --end).",
            "novolis-clockify entries create --start <iso> [--end <iso>] [--description <text>] [--project <id>] [--task <id>] [--tag <id>]... [--billable] [--type REGULAR|BREAK] [--json]",
            [],
            ["--start", "--end", "--description", "--project", "--task", "--tag", "--billable", "--type", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: true),
        new(
            "entries update",
            "Replace a time entry (Clockify PUT; --start required).",
            "novolis-clockify entries update <entryId> --start <iso> [--end <iso>] [--description <text>] [--project <id>] [--task <id>] [--tag <id>]... [--billable] [--type REGULAR|BREAK] [--json]",
            ["entryId"],
            ["--start", "--end", "--description", "--project", "--task", "--tag", "--billable", "--type", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: true),
        new(
            "entries delete",
            "Delete a time entry.",
            "novolis-clockify entries delete <entryId> --yes [--json]",
            ["entryId"],
            ["--yes", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: true),
        new(
            "timer status",
            "Show the authenticated user's running timer, if any.",
            "novolis-clockify timer status [--hydrated] [--json]",
            [],
            ["--hydrated", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: false),
        new(
            "timer start",
            "Start a running timer (time entry without end).",
            "novolis-clockify timer start [--description <text>] [--project <id>] [--task <id>] [--tag <id>]... [--billable] [--start <iso>] [--json]",
            [],
            ["--description", "--project", "--task", "--tag", "--billable", "--start", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: true),
        new(
            "timer stop",
            "Stop the currently running timer.",
            "novolis-clockify timer stop [--end <iso>] [--json]",
            [],
            ["--end", "--workspace", "--api-key", "--base-url", "--json"],
            Mutates: true),
    ];
}
