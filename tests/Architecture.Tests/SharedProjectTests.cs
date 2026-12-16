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
    public void ContractsRemainStandalone(string folder, string project)
    {
        var xml = LoadProject(folder, project);
        Assert.Empty(xml.Descendants("ProjectReference"));
        Assert.Empty(xml.Descendants("FrameworkReference"));
        Assert.Empty(xml.Descendants("PackageReference"));
    }

    /// <summary>确保当前后台服务使用通用宿主，不直接引用公共 Web 项目或 ASP.NET Core 运行时。</summary>
    /// <param name="folder">后台服务所属平台。</param>
    /// <param name="project">后台服务项目名称。</param>
    [Theory]
    [InlineData("AgentPlatform", "Agent.Worker")]
    [InlineData("CoursePlatform", "Course.Worker")]
    public void WorkersDoNotRequireWebHosting(string folder, string project)
    {
        var xml = LoadProject(folder, project);
        Assert.DoesNotContain(xml.Descendants("FrameworkReference"),
            r => (string?)r.Attribute("Include") == "Microsoft.AspNetCore.App");
        Assert.DoesNotContain(xml.Descendants("ProjectReference"),
            r => ((string?)r.Attribute("Include"))?.EndsWith("BuildingBlocks.AspNetCore.csproj",
                StringComparison.OrdinalIgnoreCase) == true);
    }

    /// <summary>按仓库布局读取项目文件，避免依赖测试进程的工作目录。</summary>
    /// <param name="folder">源码根目录下的项目分组。</param>
    /// <param name="project">与目录同名的项目文件名，不带扩展名。</param>
    /// <returns>用于检查声明依赖的项目 XML。</returns>
    private static XDocument LoadProject(string folder, string project) =>
        XDocument.Load(Path.GetFullPath(Path.Combine("../../../../../src", folder, project, project + ".csproj"),
            AppContext.BaseDirectory));
}
