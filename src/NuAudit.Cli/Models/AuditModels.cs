namespace NuAudit.Cli.Models;

public enum AuditSeverity
{
    Info,
    Warning,
    Error
}

public sealed record PackageReferenceEntry(
    string ProjectPath,
    string ProjectName,
    string PackageId,
    string Version);

public sealed record AuditFinding(
    AuditSeverity Severity,
    string RuleId,
    string PackageId,
    string Message,
    IReadOnlyList<string> AffectedProjects);

public sealed record AuditReport(
    string RootPath,
    int ProjectsScanned,
    int TotalReferences,
    IReadOnlyList<PackageReferenceEntry> References,
    IReadOnlyList<AuditFinding> Findings)
{
    public bool HasErrors => Findings.Any(f => f.Severity == AuditSeverity.Error);
    public bool HasWarnings => Findings.Any(f => f.Severity == AuditSeverity.Warning);
}
