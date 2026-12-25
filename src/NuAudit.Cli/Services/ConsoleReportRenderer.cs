using System.Text.Json;
using System.Text.Json.Serialization;
using NuAudit.Cli.Models;
using Spectre.Console;

namespace NuAudit.Cli.Services;

public static class ConsoleReportRenderer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static void RenderJson(AuditReport report)
    {
        Console.WriteLine(JsonSerializer.Serialize(report, JsonOptions));
    }

    public static void RenderTable(AuditReport report)
    {
        AnsiConsole.Write(new Rule("[bold cyan]NuAudit — .NET Dependency Auditor[/]").LeftJustified());
        AnsiConsole.MarkupLine($"[grey]Root:[/] {Markup.Escape(report.RootPath)}");
        AnsiConsole.MarkupLine(
            $"[grey]Scanned:[/] [bold]{report.ProjectsScanned}[/] project(s), [bold]{report.TotalReferences}[/] package reference(s)\n");

        if (report.ProjectsScanned == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No .csproj files found.[/]");
            return;
        }

        if (report.Findings.Count == 0)
        {
            AnsiConsole.MarkupLine("[bold green]✓ No dependency issues detected.[/]");
            return;
        }

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Severity")
            .AddColumn("Rule")
            .AddColumn("Package")
            .AddColumn("Message")
            .AddColumn("Projects");

        foreach (var finding in report.Findings)
        {
            var severityMarkup = finding.Severity switch
            {
                AuditSeverity.Error => "[bold red]ERROR[/]",
                AuditSeverity.Warning => "[bold yellow]WARN[/]",
                _ => "[blue]INFO[/]"
            };

            table.AddRow(
                severityMarkup,
                Markup.Escape(finding.RuleId),
                $"[bold]{Markup.Escape(finding.PackageId)}[/]",
                Markup.Escape(finding.Message),
                Markup.Escape(string.Join(", ", finding.AffectedProjects)));
        }

        AnsiConsole.Write(table);

        var errors = report.Findings.Count(f => f.Severity == AuditSeverity.Error);
        var warnings = report.Findings.Count(f => f.Severity == AuditSeverity.Warning);
        AnsiConsole.MarkupLine($"\nSummary: [red]{errors} error(s)[/], [yellow]{warnings} warning(s)[/].");
    }
}
