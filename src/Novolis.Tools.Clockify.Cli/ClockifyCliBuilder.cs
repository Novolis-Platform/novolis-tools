using System.CommandLine;
using Novolis.Tools.Clockify;
using Novolis.Tools.Clockify.Requests;
using Novolis.Tools.Cli;

namespace Novolis.Tools.Clockify.Cli;

/// <summary>Builds the <c>novolis-clockify</c> command tree.</summary>
internal static class ClockifyCliBuilder
{
    public static RootCommand Build()
    {
        var apiKeyOption = new Option<string?>("--api-key")
        {
            Description = $"Clockify API key. Defaults to env {ClockifyAuth.ApiKeyEnvironmentVariable}.",
            Recursive = true,
        };
        var baseUrlOption = new Option<string?>("--base-url")
        {
            Description =
                $"API base URL (default {ClockifyAuth.DefaultBaseUrl} or env {ClockifyAuth.BaseUrlEnvironmentVariable}).",
            Recursive = true,
        };
        var workspaceOption = new Option<string?>("--workspace")
        {
            Description =
                $"Workspace id. Defaults to env {ClockifyAuth.WorkspaceEnvironmentVariable}, else the user's active workspace.",
            Recursive = true,
        };
        var jsonOption = new Option<bool>("--json")
        {
            Description = "Emit one JSON document on stdout (errors as JSON on stderr). Prefer this for agents.",
            DefaultValueFactory = _ => false,
            Recursive = true,
        };

        var root = new RootCommand(
            """
            novolis-clockify — agent-friendly Clockify CLI (not an MCP)

            Auth:
              --api-key or CLOCKIFY_API_KEY
              --workspace or CLOCKIFY_WORKSPACE_ID (optional)
              --base-url or CLOCKIFY_BASE_URL (optional; regional endpoints supported)

            Agent tips:
              novolis-clockify commands --json
              novolis-clockify doctor --json
              Prefer --json on every command. Destructive deletes require --yes.
              Instants are ISO-8601 UTC, e.g. 2026-11-08T13:00:00Z.

            Examples:
              novolis-clockify whoami --json
              novolis-clockify projects list --json
              novolis-clockify timer start --description "Ship review" --project <id> --json
              novolis-clockify timer stop --json
              novolis-clockify entries list --start 2026-11-01T00:00:00Z --end 2026-11-09T00:00:00Z --json
            """)
        {
            apiKeyOption,
            baseUrlOption,
            workspaceOption,
            jsonOption,
        };

        root.Subcommands.Add(BuildCommandsCommand(jsonOption));
        root.Subcommands.Add(BuildDoctorCommand(apiKeyOption, baseUrlOption, workspaceOption, jsonOption));
        root.Subcommands.Add(BuildWhoamiCommand(apiKeyOption, baseUrlOption, workspaceOption, jsonOption));
        root.Subcommands.Add(BuildWorkspacesCommand(apiKeyOption, baseUrlOption, workspaceOption, jsonOption));
        root.Subcommands.Add(BuildProjectsCommand(apiKeyOption, baseUrlOption, workspaceOption, jsonOption));
        root.Subcommands.Add(BuildClientsCommand(apiKeyOption, baseUrlOption, workspaceOption, jsonOption));
        root.Subcommands.Add(BuildTagsCommand(apiKeyOption, baseUrlOption, workspaceOption, jsonOption));
        root.Subcommands.Add(BuildEntriesCommand(apiKeyOption, baseUrlOption, workspaceOption, jsonOption));
        root.Subcommands.Add(BuildTimerCommand(apiKeyOption, baseUrlOption, workspaceOption, jsonOption));
        return root;
    }

    static Command BuildCommandsCommand(Option<bool> jsonOption)
    {
        var command = new Command("commands", "List every command with args and options (agent discovery).");
        command.SetAction(parse =>
        {
            var json = parse.GetValue(jsonOption);
            var payload = new
            {
                tool = "novolis-clockify",
                auth =
                    new
                    {
                        apiKey = new[] { "--api-key", ClockifyAuth.ApiKeyEnvironmentVariable },
                        workspace = new[] { "--workspace", ClockifyAuth.WorkspaceEnvironmentVariable },
                        baseUrl = new[] { "--base-url", ClockifyAuth.BaseUrlEnvironmentVariable },
                    },
                commands = CommandsCatalog.All,
            };
            CliOutput.WriteSuccess(
                json,
                payload,
                () =>
                {
                    foreach (var item in CommandsCatalog.All)
                    {
                        Console.WriteLine($"{item.Name}");
                        Console.WriteLine($"  {item.Synopsis}");
                        Console.WriteLine($"  usage: {item.Usage}");
                        if (item.Mutates)
                            Console.WriteLine("  mutates: yes");
                    }
                });
            return ExitCodes.Ok;
        });
        return command;
    }

    static Command BuildDoctorCommand(
        Option<string?> apiKeyOption,
        Option<string?> baseUrlOption,
        Option<string?> workspaceOption,
        Option<bool> jsonOption)
    {
        var command = new Command("doctor", "Verify API key, connectivity, and workspace resolution.");
        command.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var user = await session.Client.GetUserAsync(token).ConfigureAwait(false);
                    var workspaceId = await session.Client
                        .ResolveWorkspaceIdAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var workspace = await session.Client.GetWorkspaceAsync(workspaceId, token)
                        .ConfigureAwait(false);
                    var payload = new
                    {
                        apiKeyConfigured = true,
                        baseUrl = ClockifyAuth.ResolveBaseUrl(parse.GetValue(baseUrlOption)).AbsoluteUri,
                        userId = user.Id,
                        email = user.Email,
                        name = user.Name,
                        workspaceId = workspace.Id,
                        workspaceName = workspace.Name,
                    };
                    CliOutput.WriteSuccess(
                        session.Json,
                        payload,
                        () =>
                        {
                            Console.WriteLine($"user: {user.Name} <{user.Email}> ({user.Id})");
                            Console.WriteLine($"workspace: {workspace.Name} ({workspace.Id})");
                            Console.WriteLine($"baseUrl: {payload.baseUrl}");
                            Console.WriteLine("ok");
                        });
                    return ExitCodes.Ok;
                },
                ct));
        return command;
    }

    static Command BuildWhoamiCommand(
        Option<string?> apiKeyOption,
        Option<string?> baseUrlOption,
        Option<string?> workspaceOption,
        Option<bool> jsonOption)
    {
        var command = new Command("whoami", "Show the authenticated Clockify user.");
        command.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var user = await session.Client.GetUserAsync(token).ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        user,
                        () =>
                        {
                            Console.WriteLine($"id: {user.Id}");
                            Console.WriteLine($"name: {user.Name}");
                            Console.WriteLine($"email: {user.Email}");
                            Console.WriteLine($"activeWorkspace: {user.ActiveWorkspace}");
                            Console.WriteLine($"defaultWorkspace: {user.DefaultWorkspace}");
                            Console.WriteLine($"status: {user.Status}");
                            Console.WriteLine($"timeZone: {user.TimeZone}");
                        });
                    return ExitCodes.Ok;
                },
                ct));
        return command;
    }

    static Command BuildWorkspacesCommand(
        Option<string?> apiKeyOption,
        Option<string?> baseUrlOption,
        Option<string?> workspaceOption,
        Option<bool> jsonOption)
    {
        var workspaces = new Command("workspaces", "Workspace operations.");

        var list = new Command("list", "List workspaces for the API key.");
        list.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var items = await session.Client.GetWorkspacesAsync(token).ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        items,
                        () =>
                        {
                            foreach (var item in items)
                                Console.WriteLine($"{item.Id}\t{item.Name}");
                        });
                    return ExitCodes.Ok;
                },
                ct));
        workspaces.Subcommands.Add(list);

        var idOption = new Option<string?>("--id")
        {
            Description = "Workspace id (default: resolved workspace).",
        };
        var get = new Command("get", "Get one workspace.") { idOption };
        get.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var workspaceId = parse.GetValue(idOption)
                                      ?? await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                                          .ConfigureAwait(false);
                    var item = await session.Client.GetWorkspaceAsync(workspaceId, token).ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        item,
                        () => Console.WriteLine($"{item.Id}\t{item.Name}"));
                    return ExitCodes.Ok;
                },
                ct));
        workspaces.Subcommands.Add(get);
        return workspaces;
    }

    static Command BuildProjectsCommand(
        Option<string?> apiKeyOption,
        Option<string?> baseUrlOption,
        Option<string?> workspaceOption,
        Option<bool> jsonOption)
    {
        var projects = new Command("projects", "Project operations.");

        var nameOption = new Option<string?>("--name") { Description = "Filter by project name." };
        var archivedOption = new Option<bool?>("--archived")
        {
            Description = "Filter archived projects (true/false).",
        };
        var pageOption = PageOption();
        var pageSizeOption = PageSizeOption();
        var list = new Command("list", "List projects.")
        {
            nameOption,
            archivedOption,
            pageOption,
            pageSizeOption,
        };
        list.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var workspaceId = await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var items = await session.Client
                        .GetProjectsAsync(
                            workspaceId,
                            new ProjectQuery
                            {
                                Name = parse.GetValue(nameOption),
                                Archived = parse.GetValue(archivedOption),
                                Page = parse.GetValue(pageOption),
                                PageSize = parse.GetValue(pageSizeOption),
                            },
                            token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        items,
                        () =>
                        {
                            foreach (var item in items)
                                Console.WriteLine($"{item.Id}\t{item.Name}\tarchived={item.Archived}\tclient={item.ClientId}");
                        });
                    return ExitCodes.Ok;
                },
                ct));
        projects.Subcommands.Add(list);

        var projectIdArg = new Argument<string>("projectId") { Description = "Project id." };
        var get = new Command("get", "Get one project.") { projectIdArg };
        get.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var workspaceId = await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var item = await session.Client
                        .GetProjectAsync(workspaceId, parse.GetValue(projectIdArg)!, token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        item,
                        () => Console.WriteLine($"{item.Id}\t{item.Name}\tclient={item.ClientId}"));
                    return ExitCodes.Ok;
                },
                ct));
        projects.Subcommands.Add(get);

        var createName = RequiredNameOption();
        var clientIdOption = new Option<string?>("--client-id") { Description = "Client id." };
        var billableOption = new Option<bool>("--billable")
        {
            Description = "Mark project billable.",
            DefaultValueFactory = _ => false,
        };
        var publicOption = new Option<bool>("--public")
        {
            Description = "Mark project public.",
            DefaultValueFactory = _ => false,
        };
        var colorOption = new Option<string?>("--color") { Description = "Hex color, e.g. #4CAF50." };
        var noteOption = new Option<string?>("--note") { Description = "Project note." };
        var create = new Command("create", "Create a project.")
        {
            createName,
            clientIdOption,
            billableOption,
            publicOption,
            colorOption,
            noteOption,
        };
        create.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var workspaceId = await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var item = await session.Client
                        .CreateProjectAsync(
                            workspaceId,
                            new CreateProjectRequest
                            {
                                Name = parse.GetValue(createName)!,
                                ClientId = parse.GetValue(clientIdOption),
                                Billable = parse.GetValue(billableOption),
                                IsPublic = parse.GetValue(publicOption),
                                Color = parse.GetValue(colorOption),
                                Note = parse.GetValue(noteOption),
                            },
                            token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        item,
                        () => Console.WriteLine($"created {item.Id}\t{item.Name}"));
                    return ExitCodes.Ok;
                },
                ct));
        projects.Subcommands.Add(create);
        return projects;
    }

    static Command BuildClientsCommand(
        Option<string?> apiKeyOption,
        Option<string?> baseUrlOption,
        Option<string?> workspaceOption,
        Option<bool> jsonOption)
    {
        var clients = new Command("clients", "Client (customer) operations.");

        var archivedOption = new Option<bool?>("--archived")
        {
            Description = "Filter archived clients (true/false).",
        };
        var pageOption = PageOption();
        var pageSizeOption = PageSizeOption();
        var list = new Command("list", "List clients.")
        {
            archivedOption,
            pageOption,
            pageSizeOption,
        };
        list.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var workspaceId = await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var items = await session.Client
                        .GetCustomersAsync(
                            workspaceId,
                            parse.GetValue(pageOption),
                            parse.GetValue(pageSizeOption),
                            parse.GetValue(archivedOption),
                            token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        items,
                        () =>
                        {
                            foreach (var item in items)
                                Console.WriteLine($"{item.Id}\t{item.Name}\tarchived={item.Archived}");
                        });
                    return ExitCodes.Ok;
                },
                ct));
        clients.Subcommands.Add(list);

        var createName = RequiredNameOption();
        var emailOption = new Option<string?>("--email") { Description = "Client email." };
        var noteOption = new Option<string?>("--note") { Description = "Client note." };
        var addressOption = new Option<string?>("--address") { Description = "Client address." };
        var create = new Command("create", "Create a client.")
        {
            createName,
            emailOption,
            noteOption,
            addressOption,
        };
        create.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var workspaceId = await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var item = await session.Client
                        .CreateCustomerAsync(
                            workspaceId,
                            new CreateCustomerRequest
                            {
                                Name = parse.GetValue(createName)!,
                                Email = parse.GetValue(emailOption),
                                Note = parse.GetValue(noteOption),
                                Address = parse.GetValue(addressOption),
                            },
                            token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        item,
                        () => Console.WriteLine($"created {item.Id}\t{item.Name}"));
                    return ExitCodes.Ok;
                },
                ct));
        clients.Subcommands.Add(create);
        return clients;
    }

    static Command BuildTagsCommand(
        Option<string?> apiKeyOption,
        Option<string?> baseUrlOption,
        Option<string?> workspaceOption,
        Option<bool> jsonOption)
    {
        var tags = new Command("tags", "Tag operations.");

        var archivedOption = new Option<bool?>("--archived")
        {
            Description = "Filter archived tags (true/false).",
        };
        var pageOption = PageOption();
        var pageSizeOption = PageSizeOption();
        var list = new Command("list", "List tags.")
        {
            archivedOption,
            pageOption,
            pageSizeOption,
        };
        list.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var workspaceId = await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var items = await session.Client
                        .GetTagsAsync(
                            workspaceId,
                            parse.GetValue(pageOption),
                            parse.GetValue(pageSizeOption),
                            parse.GetValue(archivedOption),
                            token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        items,
                        () =>
                        {
                            foreach (var item in items)
                                Console.WriteLine($"{item.Id}\t{item.Name}");
                        });
                    return ExitCodes.Ok;
                },
                ct));
        tags.Subcommands.Add(list);

        var createName = RequiredNameOption();
        var create = new Command("create", "Create a tag.") { createName };
        create.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var workspaceId = await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var item = await session.Client
                        .CreateTagAsync(
                            workspaceId,
                            new CreateTagRequest { Name = parse.GetValue(createName)! },
                            token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        item,
                        () => Console.WriteLine($"created {item.Id}\t{item.Name}"));
                    return ExitCodes.Ok;
                },
                ct));
        tags.Subcommands.Add(create);
        return tags;
    }

    static Command BuildEntriesCommand(
        Option<string?> apiKeyOption,
        Option<string?> baseUrlOption,
        Option<string?> workspaceOption,
        Option<bool> jsonOption)
    {
        var entries = new Command("entries", "Time entry operations.");

        var startOption = new Option<string?>("--start") { Description = "UTC start instant (ISO-8601)." };
        var endOption = new Option<string?>("--end") { Description = "UTC end instant (ISO-8601)." };
        var projectOption = new Option<string?>("--project") { Description = "Project id." };
        var taskOption = new Option<string?>("--task") { Description = "Task id." };
        var tagOption = new Option<string[]>("--tag")
        {
            Description = "Tag id (repeatable).",
            AllowMultipleArgumentsPerToken = true,
            DefaultValueFactory = _ => [],
        };
        var descriptionOption = new Option<string?>("--description") { Description = "Description text or filter." };
        var inProgressOption = new Option<bool>("--in-progress")
        {
            Description = "Only in-progress entries.",
            DefaultValueFactory = _ => false,
        };
        var hydratedOption = new Option<bool>("--hydrated")
        {
            Description = "Include hydrated project/task/tag details.",
            DefaultValueFactory = _ => false,
        };
        var pageOption = PageOption();
        var pageSizeOption = PageSizeOption();
        var list = new Command("list", "List time entries for the authenticated user.")
        {
            startOption,
            endOption,
            projectOption,
            taskOption,
            tagOption,
            descriptionOption,
            inProgressOption,
            hydratedOption,
            pageOption,
            pageSizeOption,
        };
        list.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var (workspaceId, user) = await session
                        .WorkspaceAndUserAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var start = parse.GetValue(startOption);
                    var end = parse.GetValue(endOption);
                    var items = await session.Client
                        .GetTimeEntriesAsync(
                            workspaceId,
                            user.Id,
                            new TimeEntryQuery
                            {
                                Description = parse.GetValue(descriptionOption),
                                Start = string.IsNullOrWhiteSpace(start)
                                    ? null
                                    : ClockifyTime.FormatUtc(ClockifyTime.ParseInstant(start, "--start")),
                                End = string.IsNullOrWhiteSpace(end)
                                    ? null
                                    : ClockifyTime.FormatUtc(ClockifyTime.ParseInstant(end, "--end")),
                                ProjectId = parse.GetValue(projectOption),
                                TaskId = parse.GetValue(taskOption),
                                TagIds = parse.GetValue(tagOption),
                                InProgress = parse.GetValue(inProgressOption) ? true : null,
                                Hydrated = parse.GetValue(hydratedOption),
                                Page = parse.GetValue(pageOption),
                                PageSize = parse.GetValue(pageSizeOption),
                            },
                            token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        items,
                        () =>
                        {
                            foreach (var item in items)
                            {
                                var interval = item.TimeInterval;
                                Console.WriteLine(
                                    $"{item.Id}\t{interval?.Start}\t{interval?.End}\t{item.ProjectId}\t{item.Description}");
                            }
                        });
                    return ExitCodes.Ok;
                },
                ct));
        entries.Subcommands.Add(list);

        var entryIdArg = new Argument<string>("entryId") { Description = "Time entry id." };
        var getHydrated = new Option<bool>("--hydrated")
        {
            Description = "Include hydrated details.",
            DefaultValueFactory = _ => false,
        };
        var get = new Command("get", "Get one time entry.") { entryIdArg, getHydrated };
        get.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var workspaceId = await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var item = await session.Client
                        .GetTimeEntryAsync(
                            workspaceId,
                            parse.GetValue(entryIdArg)!,
                            parse.GetValue(getHydrated),
                            token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        item,
                        () =>
                        {
                            Console.WriteLine($"id: {item.Id}");
                            Console.WriteLine($"description: {item.Description}");
                            Console.WriteLine($"projectId: {item.ProjectId}");
                            Console.WriteLine($"start: {item.TimeInterval?.Start}");
                            Console.WriteLine($"end: {item.TimeInterval?.End}");
                            Console.WriteLine($"duration: {item.TimeInterval?.Duration}");
                        });
                    return ExitCodes.Ok;
                },
                ct));
        entries.Subcommands.Add(get);

        var createStart = new Option<string>("--start")
        {
            Description = "UTC start instant (ISO-8601).",
            Required = true,
        };
        var createEnd = new Option<string?>("--end")
        {
            Description = "UTC end instant. Omit to start a running timer.",
        };
        var createDescription = new Option<string?>("--description") { Description = "Description text." };
        var createProject = new Option<string?>("--project") { Description = "Project id." };
        var createTask = new Option<string?>("--task") { Description = "Task id." };
        var createTags = new Option<string[]>("--tag")
        {
            Description = "Tag id (repeatable).",
            AllowMultipleArgumentsPerToken = true,
            DefaultValueFactory = _ => [],
        };
        var createBillable = new Option<bool>("--billable")
        {
            Description = "Mark billable.",
            DefaultValueFactory = _ => false,
        };
        var createType = new Option<string?>("--type")
        {
            Description = "Entry type: REGULAR or BREAK (default REGULAR).",
        };
        var create = new Command("create", "Create a time entry or start a timer.")
        {
            createStart,
            createEnd,
            createDescription,
            createProject,
            createTask,
            createTags,
            createBillable,
            createType,
        };
        create.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var workspaceId = await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var start = ClockifyTime.FormatUtc(
                        ClockifyTime.ParseInstant(parse.GetValue(createStart)!, "--start"));
                    var endRaw = parse.GetValue(createEnd);
                    var end = string.IsNullOrWhiteSpace(endRaw)
                        ? null
                        : ClockifyTime.FormatUtc(ClockifyTime.ParseInstant(endRaw, "--end"));
                    var tags = parse.GetValue(createTags) ?? [];
                    var item = await session.Client
                        .CreateTimeEntryAsync(
                            workspaceId,
                            new CreateTimeEntryRequest
                            {
                                Start = start,
                                End = end,
                                Description = parse.GetValue(createDescription),
                                ProjectId = parse.GetValue(createProject),
                                TaskId = parse.GetValue(createTask),
                                TagIds = tags.Length == 0 ? null : tags,
                                Billable = parse.GetValue(createBillable),
                                Type = parse.GetValue(createType),
                            },
                            token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        item,
                        () => Console.WriteLine($"created {item.Id}\t{item.Description}"));
                    return ExitCodes.Ok;
                },
                ct));
        entries.Subcommands.Add(create);

        var updateId = new Argument<string>("entryId") { Description = "Time entry id." };
        var updateStart = new Option<string>("--start")
        {
            Description = "UTC start instant (required by Clockify PUT).",
            Required = true,
        };
        var updateEnd = new Option<string?>("--end") { Description = "UTC end instant." };
        var updateDescription = new Option<string?>("--description") { Description = "Description text." };
        var updateProject = new Option<string?>("--project") { Description = "Project id." };
        var updateTask = new Option<string?>("--task") { Description = "Task id." };
        var updateTags = new Option<string[]>("--tag")
        {
            Description = "Tag id (repeatable).",
            AllowMultipleArgumentsPerToken = true,
            DefaultValueFactory = _ => [],
        };
        var updateBillable = new Option<bool?>("--billable") { Description = "Billable flag." };
        var updateType = new Option<string?>("--type") { Description = "REGULAR or BREAK." };
        var update = new Command("update", "Replace a time entry.")
        {
            updateId,
            updateStart,
            updateEnd,
            updateDescription,
            updateProject,
            updateTask,
            updateTags,
            updateBillable,
            updateType,
        };
        update.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var workspaceId = await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var start = ClockifyTime.FormatUtc(
                        ClockifyTime.ParseInstant(parse.GetValue(updateStart)!, "--start"));
                    var endRaw = parse.GetValue(updateEnd);
                    var end = string.IsNullOrWhiteSpace(endRaw)
                        ? null
                        : ClockifyTime.FormatUtc(ClockifyTime.ParseInstant(endRaw, "--end"));
                    var tags = parse.GetValue(updateTags) ?? [];
                    var item = await session.Client
                        .UpdateTimeEntryAsync(
                            workspaceId,
                            parse.GetValue(updateId)!,
                            new UpdateTimeEntryRequest
                            {
                                Start = start,
                                End = end,
                                Description = parse.GetValue(updateDescription),
                                ProjectId = parse.GetValue(updateProject),
                                TaskId = parse.GetValue(updateTask),
                                TagIds = tags.Length == 0 ? null : tags,
                                Billable = parse.GetValue(updateBillable),
                                Type = parse.GetValue(updateType),
                            },
                            token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        item,
                        () => Console.WriteLine($"updated {item.Id}\t{item.Description}"));
                    return ExitCodes.Ok;
                },
                ct));
        entries.Subcommands.Add(update);

        var deleteId = new Argument<string>("entryId") { Description = "Time entry id." };
        var yesOption = new Option<bool>("--yes")
        {
            Description = "Confirm deletion.",
            DefaultValueFactory = _ => false,
        };
        var delete = new Command("delete", "Delete a time entry.") { deleteId, yesOption };
        delete.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    if (!parse.GetValue(yesOption))
                    {
                        return CliOutput.WriteFailure(
                            session.Json,
                            "usage",
                            "Refusing to delete without --yes.",
                            exitCode: ExitCodes.Usage);
                    }

                    var workspaceId = await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var entryId = parse.GetValue(deleteId)!;
                    await session.Client.DeleteTimeEntryAsync(workspaceId, entryId, token).ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        new { deleted = true, id = entryId },
                        () => Console.WriteLine($"deleted {entryId}"));
                    return ExitCodes.Ok;
                },
                ct));
        entries.Subcommands.Add(delete);
        return entries;
    }

    static Command BuildTimerCommand(
        Option<string?> apiKeyOption,
        Option<string?> baseUrlOption,
        Option<string?> workspaceOption,
        Option<bool> jsonOption)
    {
        var timer = new Command("timer", "Running timer operations.");

        var hydratedOption = new Option<bool>("--hydrated")
        {
            Description = "Include hydrated details.",
            DefaultValueFactory = _ => false,
        };
        var status = new Command("status", "Show the running timer, if any.") { hydratedOption };
        status.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var (workspaceId, user) = await session
                        .WorkspaceAndUserAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var items = await session.Client
                        .GetTimeEntriesAsync(
                            workspaceId,
                            user.Id,
                            new TimeEntryQuery
                            {
                                InProgress = true,
                                Hydrated = parse.GetValue(hydratedOption),
                                Page = 1,
                                PageSize = 10,
                            },
                            token)
                        .ConfigureAwait(false);
                    var running = items.FirstOrDefault();
                    CliOutput.WriteSuccess(
                        session.Json,
                        new { running = running is not null, entry = running },
                        () =>
                        {
                            if (running is null)
                            {
                                Console.WriteLine("no running timer");
                                return;
                            }

                            Console.WriteLine($"id: {running.Id}");
                            Console.WriteLine($"description: {running.Description}");
                            Console.WriteLine($"projectId: {running.ProjectId}");
                            Console.WriteLine($"start: {running.TimeInterval?.Start}");
                        });
                    return ExitCodes.Ok;
                },
                ct));
        timer.Subcommands.Add(status);

        var descriptionOption = new Option<string?>("--description") { Description = "Description text." };
        var projectOption = new Option<string?>("--project") { Description = "Project id." };
        var taskOption = new Option<string?>("--task") { Description = "Task id." };
        var tagOption = new Option<string[]>("--tag")
        {
            Description = "Tag id (repeatable).",
            AllowMultipleArgumentsPerToken = true,
            DefaultValueFactory = _ => [],
        };
        var billableOption = new Option<bool>("--billable")
        {
            Description = "Mark billable.",
            DefaultValueFactory = _ => false,
        };
        var startOption = new Option<string?>("--start")
        {
            Description = "UTC start instant (default: now).",
        };
        var start = new Command("start", "Start a running timer.")
        {
            descriptionOption,
            projectOption,
            taskOption,
            tagOption,
            billableOption,
            startOption,
        };
        start.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var workspaceId = await session.WorkspaceAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var startRaw = parse.GetValue(startOption);
                    var startUtc = string.IsNullOrWhiteSpace(startRaw)
                        ? DateTimeOffset.UtcNow
                        : ClockifyTime.ParseInstant(startRaw, "--start");
                    var tags = parse.GetValue(tagOption) ?? [];
                    var item = await session.Client
                        .CreateTimeEntryAsync(
                            workspaceId,
                            new CreateTimeEntryRequest
                            {
                                Start = ClockifyTime.FormatUtc(startUtc),
                                Description = parse.GetValue(descriptionOption),
                                ProjectId = parse.GetValue(projectOption),
                                TaskId = parse.GetValue(taskOption),
                                TagIds = tags.Length == 0 ? null : tags,
                                Billable = parse.GetValue(billableOption),
                                Type = "REGULAR",
                            },
                            token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        item,
                        () => Console.WriteLine($"started {item.Id}\t{item.Description}"));
                    return ExitCodes.Ok;
                },
                ct));
        timer.Subcommands.Add(start);

        var endOption = new Option<string?>("--end")
        {
            Description = "UTC end instant (default: now).",
        };
        var stop = new Command("stop", "Stop the currently running timer.") { endOption };
        stop.SetAction(async (parse, ct) =>
            await CliSession.RunAsync(
                parse.GetValue(apiKeyOption),
                parse.GetValue(baseUrlOption),
                parse.GetValue(workspaceOption),
                parse.GetValue(jsonOption),
                async (session, token) =>
                {
                    var (workspaceId, user) = await session
                        .WorkspaceAndUserAsync(parse.GetValue(workspaceOption), token)
                        .ConfigureAwait(false);
                    var endRaw = parse.GetValue(endOption);
                    var endUtc = string.IsNullOrWhiteSpace(endRaw)
                        ? DateTimeOffset.UtcNow
                        : ClockifyTime.ParseInstant(endRaw, "--end");
                    var item = await session.Client
                        .StopTimerAsync(
                            workspaceId,
                            user.Id,
                            new StopTimerRequest { End = ClockifyTime.FormatUtc(endUtc) },
                            token)
                        .ConfigureAwait(false);
                    CliOutput.WriteSuccess(
                        session.Json,
                        item,
                        () => Console.WriteLine($"stopped {item.Id}\t{item.Description}\tduration={item.TimeInterval?.Duration}"));
                    return ExitCodes.Ok;
                },
                ct));
        timer.Subcommands.Add(stop);
        return timer;
    }

    static Option<int> PageOption() => new("--page")
    {
        Description = "1-based page number (default 1).",
        DefaultValueFactory = _ => 1,
    };

    static Option<int> PageSizeOption() => new("--page-size")
    {
        Description = "Page size (default 50).",
        DefaultValueFactory = _ => 50,
    };

    static Option<string> RequiredNameOption() => new("--name")
    {
        Description = "Name.",
        Required = true,
    };
}
