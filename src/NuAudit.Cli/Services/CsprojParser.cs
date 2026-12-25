using System.Xml.Linq;
using NuAudit.Cli.Models;

namespace NuAudit.Cli.Services;

/// <summary>
/// Parses MSBuild .csproj files to extract NuGet PackageReference entries.
/// </summary>
public sealed class CsprojParser
{
    public IReadOnlyList<PackageReferenceEntry> ParseFile(string csprojPath)
    {
        var content = File.ReadAllText(csprojPath);
        var projectName = Path.GetFileNameWithoutExtension(csprojPath);
        return ParseXml(content, csprojPath, projectName);
    }

    public IReadOnlyList<PackageReferenceEntry> ParseXml(
        string xmlContent,
        string projectPath,
        string projectName)
    {
        if (string.IsNullOrWhiteSpace(xmlContent))
            return [];

        var doc = XDocument.Parse(xmlContent);
        var results = new List<PackageReferenceEntry>();

        foreach (var element in doc.Descendants().Where(e => e.Name.LocalName == "PackageReference"))
        {
            var packageId = element.Attribute("Include")?.Value
                ?? element.Attribute("Update")?.Value;

            if (string.IsNullOrWhiteSpace(packageId))
                continue;

            var version = element.Attribute("Version")?.Value
                ?? element.Elements().FirstOrDefault(e => e.Name.LocalName == "Version")?.Value
                ?? string.Empty;

            results.Add(new PackageReferenceEntry(
                ProjectPath: projectPath,
                ProjectName: projectName,
                PackageId: packageId.Trim(),
                Version: version.Trim()));
        }

        return results;
    }
}
