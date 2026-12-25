using NuAudit.Cli.Models;
using NuAudit.Cli.Services;
using Xunit;

namespace NuAudit.Tests;

public sealed class DependencyAuditorTests
{
    [Fact]
    public void Analyze_DetectsVersionDriftPrereleaseFloatingAndDuplicates()
    {
        var refs = new List<PackageReferenceEntry>
        {
            new("a.csproj", "Api", "Serilog", "3.1.1"),
            new("b.csproj", "Worker", "Serilog", "4.0.0"),
            new("a.csproj", "Api", "Microsoft.Extensions.AI", "9.3.0-preview.1"),
            new("a.csproj", "Api", "Polly", "8.*"),
            new("b.csproj", "Worker", "xunit", "2.9.2"),
            new("b.csproj", "Worker", "xunit", "2.9.2")
        };

        var auditor = new DependencyAuditor();
        var findings = auditor.Analyze(refs);

        Assert.Contains(findings, f => f.RuleId == "NUA001" && f.PackageId == "Serilog");
        Assert.Contains(findings, f => f.RuleId == "NUA002" && f.PackageId == "Microsoft.Extensions.AI");
        Assert.Contains(findings, f => f.RuleId == "NUA003" && f.PackageId == "Polly");
        Assert.Contains(findings, f => f.RuleId == "NUA004" && f.PackageId == "xunit");
    }

    [Fact]
    public void Analyze_CleanReferences_ReturnsNoFindings()
    {
        var refs = new List<PackageReferenceEntry>
        {
            new("a.csproj", "Api", "Serilog", "4.0.0"),
            new("b.csproj", "Worker", "Serilog", "4.0.0")
        };

        var auditor = new DependencyAuditor();
        var findings = auditor.Analyze(refs);

        Assert.Empty(findings);
    }
}
