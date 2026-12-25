# NuAudit.Cli (`nuaudit`)

A fast **.NET 8** CLI tool built with **`System.CommandLine`** and **`Spectre.Console`** that scans `.csproj` files in a repository and audits `<PackageReference>` dependencies for common hygiene issues.

Packaged as a **`dotnet tool`** with rich terminal tables, JSON output, and strict CI exit codes.

---

## Audit Rules

| Rule | Severity | Description |
| :--- | :--- | :--- |
| `NUA001` | Warning | **Version Drift** — Same NuGet package referenced with different versions across projects |
| `NUA002` | Warning | **Prerelease Version** — Package references a `-preview`, `-alpha`, `-beta`, or `-rc` build |
| `NUA003` | Error | **Floating / Unpinned Version** — Uses `*` wildcard or omits an explicit version |
| `NUA004` | Error | **Duplicate Reference** — Same package declared more than once in a `.csproj` |

---

## Usage

### Run from source
```bash
dotnet run --project src/NuAudit.Cli -- path/to/repo
```

### Options
```text
Arguments:
  <path>  Root directory to scan for .csproj files [default: current directory]

Options:
  -f, --format <table|json>  Output format: table or json [default: table]
  -s, --strict               Exit with a non-zero status code when warnings are found
  --version                  Show version information
  -?, -h, --help             Show help and usage information
```

### Install locally as a global `dotnet tool`
```bash
dotnet pack src/NuAudit.Cli/NuAudit.Cli.csproj -c Release -o ./nupkg
dotnet tool install --global --add-source ./nupkg NuAudit.Cli
nuaudit . --strict
```

---

## Project Structure

```text
NuAudit.Cli/
├── .github/workflows/ci.yml
├── src/NuAudit.Cli/
│   ├── Models/AuditModels.cs
│   ├── Services/
│   │   ├── ConsoleReportRenderer.cs
│   │   ├── CsprojParser.cs
│   │   └── DependencyAuditor.cs
│   ├── NuAudit.Cli.csproj
│   └── Program.cs
├── tests/NuAudit.Tests/
│   ├── CsprojParserTests.cs
│   ├── DependencyAuditorTests.cs
│   └── NuAudit.Tests.csproj
└── NuAudit.Cli.sln
```
