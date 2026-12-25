using NuAudit.Cli.Services;
using Xunit;

namespace NuAudit.Tests;

public sealed class CsprojParserTests
{
    [Fact]
    public void ParseXml_ExtractsAttributeAndElementVersions()
    {
        const string xml = """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <PackageReference Include="Serilog" Version="4.0.0" />
                <PackageReference Include="Newtonsoft.Json">
                  <Version>13.0.3</Version>
                </PackageReference>
              </ItemGroup>
            </Project>
            """;

        var parser = new CsprojParser();
        var refs = parser.ParseXml(xml, "App.csproj", "App");

        Assert.Equal(2, refs.Count);
        Assert.Equal("Serilog", refs[0].PackageId);
        Assert.Equal("4.0.0", refs[0].Version);
        Assert.Equal("Newtonsoft.Json", refs[1].PackageId);
        Assert.Equal("13.0.3", refs[1].Version);
    }
}
