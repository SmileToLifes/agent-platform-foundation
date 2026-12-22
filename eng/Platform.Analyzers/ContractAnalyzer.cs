using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Platform.Analyzers;

/// <summary>对手写源代码执行项目契约检查，不依赖业务程序集。</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ContractAnalyzer : DiagnosticAnalyzer
{
    /// <summary>需编译器检查的配置规则，其他编号由配置文件检查器负责。</summary>
    private static readonly DiagnosticDescriptor StartupValidation = new("AP028",
        "校验启动选项", "BindConfiguration 链必须声明校验规则并调用 ValidateOnStart", "Configuration",
        DiagnosticSeverity.Error, true);

    /// <summary>编号与项目级强制规范保持一致。</summary>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        new[]
        {
            "禁止位置记录", "禁止主构造函数或逐字段构造传参", "业务方法只能接收一个业务对象",
            "请使用具名业务对象封装参数", "检查接口前缀或类型职责后缀", "每个文件只允许一个公开类型",
            "公开类型必须与文件同名", "使用具名结果代替元组或引用传出参数",
            "异步业务方法需将 cancellationToken 置末", "缺少中文 XML 文档",
            "数据契约使用显式 init 属性", "异步方法使用 Async 后缀",
            "模块目录与类型职责或命名空间不一致，应使用 {0}", "服务或仓储须按所在层命名并实现同名 I 接口，预期 {0}",
            "控制器必须位于 Controllers 目录", "控制器必须继承 ApiControllerBase",
            "控制器名称必须以 Controller 结尾", "控制器禁止直接依赖仓储或 DbContext",
            "控制器禁止直接依赖领域服务或应用服务实现", "控制器操作须显式声明 HTTP 方法及路由",
            "业务接口须使用控制器，禁止直接映射业务路由", "控制器参数须显式声明绑定来源",
            "配置类型必须使用 Options 后缀", "配置类型必须放在 Options 目录"
        }.Select((message, index) => new DiagnosticDescriptor($"AP{index + 1:000}",
            message, message, "Contracts", DiagnosticSeverity.Error, true)).Append(StartupValidation).ToImmutableArray();

    /// <summary>注册并发语法分析规则，跳过自动生成的代码。</summary>
    /// <param name="context">Roslyn 分析上下文。</param>
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterSyntaxNodeAction(CheckType, SyntaxKind.ClassDeclaration, SyntaxKind.StructDeclaration,
            SyntaxKind.RecordDeclaration, SyntaxKind.RecordStructDeclaration, SyntaxKind.InterfaceDeclaration,
            SyntaxKind.EnumDeclaration);
        context.RegisterSyntaxNodeAction(CheckMethod, SyntaxKind.MethodDeclaration);
        context.RegisterSyntaxNodeAction(CheckController, SyntaxKind.ClassDeclaration);
        context.RegisterSyntaxNodeAction(CheckRoute, SyntaxKind.InvocationExpression);
        context.RegisterSyntaxNodeAction(CheckBinding, SyntaxKind.InvocationExpression);
        context.RegisterSyntaxNodeAction(CheckMember, SyntaxKind.MethodDeclaration, SyntaxKind.PropertyDeclaration,
            SyntaxKind.ConstructorDeclaration, SyntaxKind.FieldDeclaration, SyntaxKind.EnumMemberDeclaration);
    }

    /// <summary>约束直接从配置节绑定的选项，避免等到第一个业务请求才发现无效配置。</summary>
    /// <param name="context">调用节点。</param>
    private void CheckBinding(SyntaxNodeAnalysisContext context)
    {
        var call = (InvocationExpressionSyntax)context.Node;
        if (call.Expression is not MemberAccessExpressionSyntax { Name.Identifier.ValueText: "BindConfiguration" } ||
            context.SemanticModel.GetSymbolInfo(call).Symbol is not IMethodSymbol method ||
            method.ContainingNamespace.ToDisplayString() != "Microsoft.Extensions.DependencyInjection") return;
        if (method.ReturnType is INamedTypeSymbol { TypeArguments.Length: 1 } binding &&
            !binding.TypeArguments[0].Name.EndsWith("Options", StringComparison.Ordinal))
            context.ReportDiagnostic(Diagnostic.Create(SupportedDiagnostics[22], call.GetLocation()));

        var validation = false;
        var onStart = false;
        while (call.Parent is MemberAccessExpressionSyntax next && next.Parent is InvocationExpressionSyntax invocation)
        {
            validation |= next.Name.Identifier.ValueText is "Validate" or "ValidateDataAnnotations";
            onStart |= next.Name.Identifier.ValueText == "ValidateOnStart";
            call = invocation;
        }
        if (!validation || !onStart)
            context.ReportDiagnostic(Diagnostic.Create(StartupValidation, call.GetLocation()));
    }

    /// <summary>检查成员文档，构造函数仅允许依赖注入和单个业务对象。</summary>
    /// <param name="context">成员语法上下文。</param>
    private void CheckMember(SyntaxNodeAnalysisContext context)
    {
        var member = context.Node;
        var comment = member.GetLeadingTrivia().ToFullString();
        if (!comment.Contains("<summary>") ||
            !comment.Any(c => c is >= '一' and <= '鿿'))
            context.ReportDiagnostic(Diagnostic.Create(SupportedDiagnostics[9], member.GetFirstToken().GetLocation()));
        if (member is not ConstructorDeclarationSyntax ctor ||
            context.SemanticModel.GetDeclaredSymbol(ctor) is not IMethodSymbol method) return;
        var values = method.Parameters.Where(p => p.Type.TypeKind != TypeKind.Interface &&
            p.Type.TypeKind != TypeKind.Delegate && !p.Type.Name.EndsWith("Client", StringComparison.Ordinal) &&
            !p.Type.Name.EndsWith("DbContext", StringComparison.Ordinal)).ToArray();
        if (values.Length > 1 || values.Any(p => p.Type.SpecialType != SpecialType.None || p.Type.Name == "Guid"))
            context.ReportDiagnostic(Diagnostic.Create(SupportedDiagnostics[2], ctor.Identifier.GetLocation()));
    }

    /// <summary>按声明检查主构造函数、文件布局和传输契约。</summary>
    /// <param name="context">语法和诊断上下文。</param>
    private void CheckType(SyntaxNodeAnalysisContext context)
    {
        var type = (BaseTypeDeclarationSyntax)context.Node;
        var name = type.Identifier.ValueText;
        void Report(int id) => context.ReportDiagnostic(Diagnostic.Create(SupportedDiagnostics[id - 1], type.Identifier.GetLocation()));
        if (type is TypeDeclarationSyntax && type.Parent is not TypeDeclarationSyntax &&
            type.Modifiers.Any(SyntaxKind.PublicKeyword) && type is not InterfaceDeclarationSyntax)
        {
            var optionsFolder = Path.GetFileName(Path.GetDirectoryName(type.SyntaxTree.FilePath)) == "Options";
            var optionsType = name.EndsWith("Options", StringComparison.Ordinal);
            if (optionsFolder && !optionsType) Report(23);
            if (optionsType && !optionsFolder) Report(24);
        }
        if (type is TypeDeclarationSyntax { ParameterList: not null })
            Report(type is RecordDeclarationSyntax ? 1 : 2);
        if (type is InterfaceDeclarationSyntax && (name.Length < 2 || name[0] != 'I' || !char.IsUpper(name[1])))
            Report(5);
        if (type.Parent is not TypeDeclarationSyntax) CheckLayout(context);
        if (!type.Modifiers.Any(SyntaxKind.PublicKeyword) || type.Parent is TypeDeclarationSyntax) return;
        var file = Path.GetFileNameWithoutExtension(type.SyntaxTree.FilePath);
        var partial = type.Modifiers.Any(SyntaxKind.PartialKeyword);
        if (!partial && file != name) Report(7);
        if (type.SyntaxTree.GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>()
            .Count(x => x.Parent is not TypeDeclarationSyntax && x.Modifiers.Any(SyntaxKind.PublicKeyword)) > 1) Report(6);
        var docs = type.GetLeadingTrivia().ToFullString();
        if (!partial && (!docs.Contains("<summary>") || !docs.Any(c => c is >= '一' and <= '鿿'))) Report(10);
        if (name.EndsWith("Info") || name.EndsWith("Args") || name.EndsWith("Params") || name.EndsWith("DTO")) Report(5);
        if (type is TypeDeclarationSyntax data &&
            new[] { "Request", "Response", "Dto", "Result", "Criteria" }.Any(x => name.EndsWith(x, StringComparison.Ordinal)) &&
            data.Members.OfType<PropertyDeclarationSyntax>().Any(x => x.AccessorList?.Accessors.Any(a =>
                a.IsKind(SyntaxKind.SetAccessorDeclaration)) == true)) Report(11);
    }

    /// <summary>依据模块项目和文件相对路径检查类型所在层、命名空间与配对接口。</summary>
    /// <param name="context">顶层类型声明。</param>
    private void CheckLayout(SyntaxNodeAnalysisContext context)
    {
        var declaration = (BaseTypeDeclarationSyntax)context.Node;
        var path = declaration.SyntaxTree.FilePath.Replace('\\', '/').Split('/');
        var start = Array.LastIndexOf(path, "Modules");
        if (start < 1 || path[start - 1] != "AgentPlatform" || path.Length < start + 4) return;

        var module = path[start + 1];
        var project = path[start + 2];
        var folder = path.Length == start + 4 ? "" : path[start + 3];
        var name = declaration.Identifier.ValueText;
        var contract = declaration is InterfaceDeclarationSyntax;
        var symbol = context.SemanticModel.GetDeclaredSymbol(declaration);
        if (symbol is null) return;
        var expectedNamespace = string.Join(".", path, start + 2, path.Length - start - 3);
        void Report(int number, string expected) => context.ReportDiagnostic(Diagnostic.Create(
            SupportedDiagnostics[number - 1], declaration.Identifier.GetLocation(), expected));
        if (symbol.ContainingNamespace.ToDisplayString() != expectedNamespace) Report(13, expectedNamespace);

        // 同名实现必须绑定本模块指定层的接口，不能以无关程序集的接口替代。
        var isRepository = name.EndsWith("Repository", StringComparison.Ordinal) || folder is "Repositories" or "IRepositories";
        var isService = name.EndsWith("Service", StringComparison.Ordinal) || folder is "Services" or "IServices";
        if (isRepository || isService)
        {
            var domain = project == module + ".Domain" || name.EndsWith("DomainService", StringComparison.Ordinal);
            var suffix = isRepository ? "Repository" : domain ? "DomainService" : "AppService";
            var api = module + (isRepository ? ".Domain.IRepositories" : domain ? ".Domain.IServices" : ".Application.Contracts.IServices");
            var implementation = module + (isRepository ? ".EntityFrameworkCore.Repositories" : domain ? ".Domain.Services" : ".Application.Services");
            var expected = contract ? api : implementation;
            if (expectedNamespace != expected) Report(13, expected);
            if (!name.EndsWith(suffix, StringComparison.Ordinal) || name.Length <= suffix.Length + (contract ? 1 : 0) ||
                (!contract && !symbol.AllInterfaces.Any(i => i.Name == "I" + name && i.ContainingNamespace.ToDisplayString() == api)))
                Report(14, expected + "." + (contract ? "I" : "") + "Xxx" + suffix);
            return;
        }

        var target = name switch
        {
            _ when name.EndsWith("Endpoints", StringComparison.Ordinal) => "Endpoints",
            _ when name.EndsWith("Dto", StringComparison.Ordinal) => "Dtos",
            _ when name.EndsWith("Request", StringComparison.Ordinal) => "Requests",
            _ when name.EndsWith("Result", StringComparison.Ordinal) => "Results",
            _ when name.EndsWith("Response", StringComparison.Ordinal) => "Responses",
            _ when name.EndsWith("Scope", StringComparison.Ordinal) => "Scopes",
            _ when name.EndsWith("Criteria", StringComparison.Ordinal) => "Criteria",
            _ when name.EndsWith("Summary", StringComparison.Ordinal) => "Summaries",
            _ when name.EndsWith("Context", StringComparison.Ordinal) && !name.EndsWith("DbContext", StringComparison.Ordinal) => "Contexts",
            _ when name.EndsWith("Item", StringComparison.Ordinal) && project.EndsWith(".Contracts", StringComparison.Ordinal) => "Items",
            _ => null
        };
        if (folder is "Entitys" or "Repositorys" or "IRepositorys") Report(13, "Entities / Repositories / IRepositories");
        if (target != null && target != folder) Report(13, target);
        if (folder == "Controllers" && project != module + ".HttpApi") Report(13, module + ".HttpApi.Controllers");
        if (folder == "Endpoints" && project != module + ".HttpApi") Report(13, module + ".HttpApi.Endpoints");
    }

    /// <summary>识别业务控制器及禁止直接注入的框架基类。</summary>
    /// <param name="type">待检查的类型。</param>
    /// <param name="baseName">基类全名。</param>
    /// <returns>是否继承指定类型。</returns>
    private static bool DerivesFrom(ITypeSymbol type, string baseName)
    {
        for (var current = type; current != null; current = current.BaseType)
            if (current.ToDisplayString() == baseName) return true;
        return false;
    }

    /// <summary>平台控制器基类全名。</summary>
    private const string PlatformController = "BuildingBlocks.AspNetCore.Controllers.ApiControllerBase";

    /// <summary>检查控制器位置、基类、命名及构造依赖。</summary>
    /// <param name="context">类声明。</param>
    private void CheckController(SyntaxNodeAnalysisContext context)
    {
        var declaration = (ClassDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(declaration) is not INamedTypeSymbol type ||
            type.IsAbstract || type.DeclaredAccessibility != Accessibility.Public ||
            (!type.Name.EndsWith("Controller", StringComparison.Ordinal) &&
             !DerivesFrom(type, "Microsoft.AspNetCore.Mvc.ControllerBase"))) return;
        void Report(int number) => context.ReportDiagnostic(Diagnostic.Create(
            SupportedDiagnostics[number - 1], declaration.Identifier.GetLocation()));
        if (Path.GetFileName(Path.GetDirectoryName(declaration.SyntaxTree.FilePath)) != "Controllers") Report(15);
        if (!DerivesFrom(type, PlatformController)) Report(16);
        if (!type.Name.EndsWith("Controller", StringComparison.Ordinal)) Report(17);
        foreach (var dependency in type.InstanceConstructors.SelectMany(c => c.Parameters).Select(p => p.Type))
        {
            if (dependency.Name.EndsWith("Repository", StringComparison.Ordinal) ||
                DerivesFrom(dependency, "Microsoft.EntityFrameworkCore.DbContext")) Report(18);
            if (dependency.Name.EndsWith("DomainService", StringComparison.Ordinal) ||
                (dependency.TypeKind != TypeKind.Interface && dependency.Name.EndsWith("AppService", StringComparison.Ordinal)))
                Report(19);
        }
    }

    /// <summary>保留基础设施探针，拦截手写业务 Minimal API 路由。</summary>
    /// <param name="context">方法调用。</param>
    private void CheckRoute(SyntaxNodeAnalysisContext context)
    {
        var call = (InvocationExpressionSyntax)context.Node;
        if (call.Expression is not MemberAccessExpressionSyntax access ||
            access.Name.Identifier.ValueText is not ("MapGet" or "MapPost" or "MapPut" or "MapPatch" or "MapDelete" or "MapMethods"))
            return;
        if (context.SemanticModel.GetSymbolInfo(call).Symbol is not IMethodSymbol method ||
            method.ContainingNamespace.ToDisplayString() != "Microsoft.AspNetCore.Builder") return;
        if (method.Name == "MapGet" && call.ArgumentList.Arguments.Count > 0 &&
            context.SemanticModel.GetConstantValue(call.ArgumentList.Arguments[0].Expression).Value is "/health/live" or "/health/ready")
            return;
        context.ReportDiagnostic(Diagnostic.Create(SupportedDiagnostics[20], access.Name.GetLocation()));
    }

    /// <summary>排除外部固定签名，按语义检查业务方法和接口实现。</summary>
    /// <param name="context">正在检查的方法。</param>
    private void CheckMethod(SyntaxNodeAnalysisContext context)
    {
        var node = (MethodDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(node) is not IMethodSymbol method || method.IsOverride) return;
        var owner = method.ContainingType;
        foreach (var attribute in method.GetAttributes())
            for (var type = attribute.AttributeClass; type != null; type = type.BaseType)
                if (type.ToDisplayString() == "Xunit.FactAttribute") return;
        if (owner.AllInterfaces.Any(i => !i.Locations.Any(l => l.IsInSource) &&
            (i.ContainingAssembly.Name.StartsWith("Microsoft.", StringComparison.Ordinal) ||
             i.ContainingAssembly.Name.StartsWith("System.", StringComparison.Ordinal)) &&
            i.GetMembers(method.Name).Any(m => SymbolEqualityComparer.Default.Equals(owner.FindImplementationForInterfaceMember(m), method))))
            return;
        // ASP.NET 中间件的入口签名由运行时规定。
        if (owner.Name == "RequestIdMiddleware" && method.Name == "InvokeAsync") return;
        void Report(int id) => context.ReportDiagnostic(Diagnostic.Create(SupportedDiagnostics[id - 1], node.Identifier.GetLocation()));
        var args = method.IsExtensionMethod ? method.Parameters.RemoveAt(0) : method.Parameters;
        var asyncResult = method.ReturnType.Name is "Task" or "ValueTask" or "IAsyncEnumerable";
        var token = args.LastOrDefault()?.Type.ToDisplayString() == "System.Threading.CancellationToken";
        if (asyncResult && !method.Name.EndsWith("Async", StringComparison.Ordinal)) Report(12);
        if ((asyncResult && !token) || (token && args[args.Length - 1].Name != "cancellationToken") ||
            args.Take(Math.Max(0, args.Length - 1)).Any(a => a.Type.ToDisplayString() == "System.Threading.CancellationToken")) Report(9);
        if (args.Any(a => a.RefKind is RefKind.Ref or RefKind.Out) || method.ReturnType.IsTupleType ||
            method.ReturnType is INamedTypeSymbol { TypeArguments.Length: 1 } result && result.TypeArguments[0].IsTupleType) Report(8);
        // 仅控制器公开操作可同时绑定路由、查询和请求体，内部业务方法继续检查单一对象。
        if (method.DeclaredAccessibility == Accessibility.Public && !method.IsStatic &&
            DerivesFrom(owner, "Microsoft.AspNetCore.Mvc.ControllerBase") &&
            !method.GetAttributes().Any(a => a.AttributeClass?.Name == "NonActionAttribute"))
        {
            var verbs = method.GetAttributes().Where(a => a.AttributeClass?.Name is "HttpGetAttribute" or
                "HttpPostAttribute" or "HttpPutAttribute" or "HttpPatchAttribute" or "HttpDeleteAttribute").ToArray();
            if (verbs.Length != 1 || (verbs[0].ConstructorArguments.Length == 0 &&
                !owner.GetAttributes().Concat(method.GetAttributes()).Any(a => a.AttributeClass?.Name == "RouteAttribute")))
                Report(20);
            if (args.Any(p => p.Type.ToDisplayString() != "System.Threading.CancellationToken" &&
                !p.GetAttributes().Any(a => a.AttributeClass?.Name is "FromRouteAttribute" or "FromBodyAttribute" or
                    "FromQueryAttribute" or "FromFormAttribute" or "FromHeaderAttribute"))) Report(22);
            return;
        }
        if (args.Length > (token ? 2 : 1)) Report(3);
        else if (args.Length == (token ? 2 : 1))
        {
            var t = args[0].Type;
            if (args[0].IsParams || t.IsTupleType || t.TypeKind is TypeKind.Array or TypeKind.Enum or TypeKind.Dynamic ||
                t.SpecialType != SpecialType.None || t.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T || t.Name is "Guid" or "DateOnly" or "DateTimeOffset" ||
                t.ContainingNamespace?.ToString() == "System.Collections.Generic") Report(4);
        }
    }
}
