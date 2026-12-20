using System.Xml.Linq;
using Xunit;

/// <summary>防止公共契约间接依赖业务宿主，或后台进程重新引入 Web 运行时。</summary>
public sealed class SharedProjectTests
{
    /// <summary>验证公共核心与向量契约均可单独引用，且不依赖 Web 框架和其他项目。</summary>
    /// <param name="folder">项目所属的源码目录。</param>
    /// <param name="project">需要保持轻量的契约项目名称。</param>
    [Theory]
    [InlineData("BuildingBlocks", "BuildingBlocks.Core")]
    [InlineData("AgentPlatform", "VectorService.Contracts")]
    [InlineData("AgentPlatform/Modules/Dictionaries", "Dictionaries.Application.Contracts")]
    [InlineData("AgentPlatform/Modules/Tools", "Tools.Application.Contracts")]
    [InlineData("AgentPlatform/Modules/ModelGateway", "ModelGateway.Application.Contracts")]
    public void ContractsRemainStandalone(string folder, string project)
    {
        var xml = LoadProject(new ProjectLocation { Folder = folder, Project = project });
        Assert.Empty(xml.Descendants("ProjectReference"));
        Assert.Empty(xml.Descendants("FrameworkReference"));
        Assert.Empty(xml.Descendants("PackageReference"));
    }

    /// <summary>限制执行循环的依赖方向，模型和 MCP SDK 只能由适配器装配。</summary>
    /// <param name="project">被检查的运行时项目。</param>
    [Theory]
    [InlineData("Runtime.Application")]
    [InlineData("Runtime.Application.Contracts")]
    public void RuntimeOnlyUsesBusinessContracts(string project)
    {
        var xml = LoadProject(new ProjectLocation { Folder = "AgentPlatform/Modules/Runtime", Project = project });
        Assert.Empty(xml.Descendants("PackageReference"));
        var references = xml.Descendants("ProjectReference")
            .Select(r => Path.GetFileNameWithoutExtension(r.Attribute("Include")!.Value.Replace('\\', '/')))
            .Order(StringComparer.Ordinal).ToArray();
        string[] expected = project == "Runtime.Application"
            ? ["ModelGateway.Application.Contracts", "Runtime.Application.Contracts", "Tools.Application.Contracts"]
            : ["ModelGateway.Application.Contracts", "Tools.Application.Contracts"];
        Assert.Equal(expected, references);
    }

    /// <summary>确保当前后台服务使用通用宿主，不直接引用公共 Web 项目或 ASP.NET Core 运行时。</summary>
    /// <param name="folder">后台服务所属平台。</param>
    /// <param name="project">后台服务项目名称。</param>
    [Theory]
    [InlineData("AgentPlatform", "Agent.Worker")]
    [InlineData("CoursePlatform", "Course.Worker")]
    public void WorkersDoNotRequireWebHosting(string folder, string project)
    {
        var xml = LoadProject(new ProjectLocation { Folder = folder, Project = project });
        Assert.DoesNotContain(xml.Descendants("FrameworkReference"),
            r => (string?)r.Attribute("Include") == "Microsoft.AspNetCore.App");
        Assert.DoesNotContain(xml.Descendants("ProjectReference"),
            r => ((string?)r.Attribute("Include"))?.EndsWith("BuildingBlocks.AspNetCore.csproj",
                StringComparison.OrdinalIgnoreCase) == true);
    }

    /// <summary>待检查项目的相对位置。</summary>
    private sealed class ProjectLocation
    {
        /// <summary>所属目录。</summary>
        public required string Folder { get; init; }
        /// <summary>项目名称。</summary>
        public required string Project { get; init; }
    }

    /// <summary>按仓库布局读取项目文件。</summary>
    /// <param name="location">项目位置。</param>
    /// <returns>项目声明。</returns>
    private static XDocument LoadProject(ProjectLocation location) =>
        XDocument.Load(Path.GetFullPath(Path.Combine("../../../../../src", location.Folder, location.Project,
            location.Project + ".csproj"), AppContext.BaseDirectory));
}
