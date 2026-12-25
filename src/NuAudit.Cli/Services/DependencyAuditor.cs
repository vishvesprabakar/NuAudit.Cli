using NuAudit.Cli.Models;

namespace NuAudit.Cli.Services;

/// <summary>
/// Scans a directory tree for .csproj files and audits NuGet package references.
/// </summary>
public sealed class DependencyAuditor
{
    private static readonly HashSet<string> IgnoredDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", ".git", ".vs", "node_modules", "TestResults"
    };

    private readonly CsprojParser _parser;

    public DependencyAuditor(CsprojParser? parser = null)
    {
        _parser = parser ?? new CsprojParser();
    }

    public AuditReport AuditDirectory(string rootPath)
    {
        var fullRoot = Path.GetFullPath(rootPath);
        if (!Directory.Exists(fullRoot))
            throw new DirectoryNotFoundException($"Directory not found: {fullRoot}");

        var csprojFiles = FindCsprojFiles(fullRoot).ToList();
        var references = new List<PackageReferenceEntry>();

        foreach (var file in csprojFiles)
        {
            references.AddRange(_parser.ParseFile(file));
        }

        var findings = Analyze(references);

        return new AuditReport(
            RootPath: fullRoot,
            ProjectsScanned: csprojFiles.Count,
            TotalReferences: references.Count,
            References: references,
            Findings: findings);
    }

    public IReadOnlyList<AuditFinding> Analyze(IReadOnlyList<PackageReferenceEntry> references)
    {
        var findings = new List<AuditFinding>();

        // NUA004: Duplicate PackageReference in the same project
        var duplicates = references
            .GroupBy(r => (r.ProjectPath, PackageId: r.PackageId.ToLowerInvariant()))
            .Where(g => g.Count() > 1);

        foreach (var dup in duplicates)
        {
            var first = dup.First();
            findings.Add(new AuditFinding(
                Severity: AuditSeverity.Error,
                RuleId: "NUA004",
                PackageId: first.PackageId,
                Message: $"Duplicate PackageReference declared {dup.Count()} times in {first.ProjectName}.",
                AffectedProjects: [first.ProjectName]));
        }

        // NUA001: Version drift across projects
        var byPackage = references
            .Where(r => !string.IsNullOrWhiteSpace(r.Version))
            .GroupBy(r => r.PackageId, StringComparer.OrdinalIgnoreCase);

        foreach (var group in byPackage)
        {
            var versions = group
                .Select(r => r.Version)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(v => v, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (versions.Count > 1)
            {
                var projects = group
                    .Select(r => $"{r.ProjectName} ({r.Version})")
                    .Distinct()
                    .OrderBy(p => p)
                    .ToList();

                findings.Add(new AuditFinding(
                    Severity: AuditSeverity.Warning,
                    RuleId: "NUA001",
                    PackageId: group.First().PackageId,
                    Message: $"Version drift detected: {string.Join(", ", versions)}.",
                    AffectedProjects: projects));
            }
        }

        // NUA002: Prerelease versions
        var prereleases = references
            .Where(r => r.Version.Contains('-', StringComparison.Ordinal))
            .GroupBy(r => (r.PackageId.ToLowerInvariant(), r.Version.ToLowerInvariant()));

        foreach (var pre in prereleases)
        {
            var first = pre.First();
            var projects = pre.Select(r => r.ProjectName).Distinct().OrderBy(p => p).ToList();
            findings.Add(new AuditFinding(
                Severity: AuditSeverity.Warning,
                RuleId: "NUA002",
                PackageId: first.PackageId,
                Message: $"Prerelease version '{first.Version}' is referenced.",
                AffectedProjects: projects));
        }

        // NUA003: Floating or missing versions
        var unpinned = references
            .Where(r => string.IsNullOrWhiteSpace(r.Version) || r.Version.Contains('*', StringComparison.Ordinal))
            .GroupBy(r => r.PackageId, StringComparer.OrdinalIgnoreCase);

        foreach (var item in unpinned)
        {
            var first = item.First();
            var projects = item.Select(r => r.ProjectName).Distinct().OrderBy(p => p).ToList();
            var reason = string.IsNullOrWhiteSpace(first.Version)
                ? "No explicit Version attribute/element (if not using Central Package Management, pin a version)."
                : $"Floating version '{first.Version}' is not reproducible.";

            findings.Add(new AuditFinding(
                Severity: AuditSeverity.Error,
                RuleId: "NUA003",
                PackageId: first.PackageId,
                Message: reason,
                AffectedProjects: projects));
        }

        return findings
            .OrderByDescending(f => f.Severity)
            .ThenBy(f => f.RuleId, StringComparer.Ordinal)
            .ThenBy(f => f.PackageId, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static IEnumerable<string> FindCsprojFiles(string root)
    {
        var pending = new Stack<string>();
        pending.Push(root);

        while (pending.Count > 0)
        {
            var current = pending.Pop();

            foreach (var file in Directory.EnumerateFiles(current, "*.csproj", SearchOption.TopDirectoryOnly))
                yield return file;

            foreach (var dir in Directory.EnumerateDirectories(current))
            {
                var name = Path.GetFileName(dir);
                if (!IgnoredDirectories.Contains(name))
                    pending.Push(dir);
            }
        }
    }
}
