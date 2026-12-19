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
    /// <summary>编号与项目级强制规范保持一致。</summary>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        new[]
        {
            "禁止位置记录", "禁止主构造函数或逐字段构造传参", "业务方法只能接收一个业务对象",
            "请使用具名业务对象封装参数", "检查接口前缀或类型职责后缀", "每个文件只允许一个公开类型",
            "公开类型必须与文件同名", "使用具名结果代替元组或引用传出参数",
            "异步业务方法需将 cancellationToken 置末", "缺少中文 XML 文档",
            "数据契约使用显式 init 属性", "异步方法使用 Async 后缀"
        }.Select((message, index) => new DiagnosticDescriptor($"AP{index + 1:000}",
            message, message, "Contracts", DiagnosticSeverity.Error, true)).ToImmutableArray();

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterSyntaxNodeAction(CheckType, SyntaxKind.ClassDeclaration, SyntaxKind.StructDeclaration,
            SyntaxKind.RecordDeclaration, SyntaxKind.RecordStructDeclaration, SyntaxKind.InterfaceDeclaration,
            SyntaxKind.EnumDeclaration);
        context.RegisterSyntaxNodeAction(CheckMethod, SyntaxKind.MethodDeclaration);
        context.RegisterSyntaxNodeAction(CheckMember, SyntaxKind.MethodDeclaration, SyntaxKind.PropertyDeclaration,
            SyntaxKind.ConstructorDeclaration, SyntaxKind.FieldDeclaration, SyntaxKind.EnumMemberDeclaration);
    }

    /// <summary>检查成员文档，构造函数仅允许依赖注入和单个业务对象。</summary>
    /// <param name="context">成员语法上下文。</param>
    private void CheckMember(SyntaxNodeAnalysisContext context)
    {
        var member = context.Node;
        var comment = member.GetLeadingTrivia().ToFullString();
        if (!comment.Contains("<inheritdoc") && (!comment.Contains("<summary>") ||
            !comment.Any(c => c is >= '一' and <= '鿿')))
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
        if (type is TypeDeclarationSyntax { ParameterList: not null })
            Report(type is RecordDeclarationSyntax ? 1 : 2);
        if (type is InterfaceDeclarationSyntax && (name.Length < 2 || name[0] != 'I' || !char.IsUpper(name[1])))
            Report(5);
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
        if ((asyncResult && !token) || (token && args[^1].Name != "cancellationToken") ||
            args.Take(Math.Max(0, args.Length - 1)).Any(a => a.Type.ToDisplayString() == "System.Threading.CancellationToken")) Report(9);
        if (args.Any(a => a.RefKind is RefKind.Ref or RefKind.Out) || method.ReturnType.IsTupleType ||
            method.ReturnType is INamedTypeSymbol { TypeArguments: [{ IsTupleType: true }] }) Report(8);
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
