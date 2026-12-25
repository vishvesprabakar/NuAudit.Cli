using System.CommandLine;
using NuAudit.Cli.Services;
using Spectre.Console;

var pathArgument = new Argument<DirectoryInfo>(
    name: "path",
    getDefaultValue: () => new DirectoryInfo(Directory.GetCurrentDirectory()),
    description: "Root directory to scan for .csproj files.");

var formatOption = new Option<string>(
    aliases: ["--format", "-f"],
    getDefaultValue: () => "table",
    description: "Output format: table or json.");

var strictOption = new Option<bool>(
    aliases: ["--strict", "-s"],
    getDefaultValue: () => false,
    description: "Exit with a non-zero status code when warnings are found.");

var rootCommand = new RootCommand("Audit .NET .csproj files for NuGet version drift, prereleases, floating versions, and duplicates.")
{
    pathArgument,
    formatOption,
    strictOption
};

rootCommand.SetHandler((DirectoryInfo path, string format, bool strict) =>
{
    if (!path.Exists)
    {
        AnsiConsole.MarkupLine($"[red]Error:[/] Directory does not exist: {Markup.Escape(path.FullName)}");
        Environment.ExitCode = 1;
        return;
    }

    var auditor = new DependencyAuditor();
    var report = auditor.AuditDirectory(path.FullName);

    if (string.Equals(format, "json", StringComparison.OrdinalIgnoreCase))
    {
        ConsoleReportRenderer.RenderJson(report);
    }
    else
    {
        ConsoleReportRenderer.RenderTable(report);
    }

    if (report.HasErrors || (strict && report.HasWarnings))
    {
        Environment.ExitCode = 1;
    }
}, pathArgument, formatOption, strictOption);

return await rootCommand.InvokeAsync(args);
