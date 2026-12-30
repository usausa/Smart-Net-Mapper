namespace Smart.Mapper.Generator;

using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using Smart.Mapper.Generator.Models;

using SourceGenerateHelper;

[Generator]
public sealed class MapperGenerator : IIncrementalGenerator
{
    // ------------------------------------------------------------
    // Initialize / 初期化
    // ------------------------------------------------------------

    // [Mapper] 属性を持つメソッドを検出し、ソース生成パイプラインを登録する。
    // Discovers methods decorated with [Mapper] and registers the source generation pipeline.
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var methodProvider = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                Names.MapperAttribute,
                static (syntax, _) => IsMethodSyntax(syntax),
                static (context, _) => MapperModelBuilder.BuildModel(context))
            .Collect();

        context.ReportDiagnostics(methodProvider.SelectMany(static (methods, _) => SelectDiagnostics(methods)));

        // The profile of the assembly is looked at once, so that a culture of it that is not a culture name is reported
        // once, at the profile, and not for every mapper taking it
        context.ReportDiagnostics(context.CompilationProvider
            .SelectMany(static (compilation, _) => MapperModelBuilder.ValidateAssemblyProfile(compilation)));

        // The source does not depend on the locations the diagnostics are reported at (the warnings, and the
        // attributes), which change as the code around them moves
        var groups = methodProvider.SelectMany(static (methods, _) =>
        {
            var collisions = FindHintNameCollisions(methods);
            return methods.SelectValue()
                .Where(x => !collisions.ContainsKey(GetHintName(x.Namespace, x.ClassName)))
                .Select(static x => x with { Warnings = default, AttributeLocations = default })
                .GroupBy(static x => new { x.Namespace, x.ClassName })
                .Select(static g => new ClassMethodsModel(g.Key.Namespace, g.Key.ClassName, new EquatableArray<MapperMethodModel>(g)))
                .ToImmutableArray();
        });
        context.RegisterSourceOutput(
            groups,
            static (context, group) => Execute(context, group));
    }

    // ------------------------------------------------------------
    // Parser / 解析
    // ------------------------------------------------------------

    private static bool IsMethodSyntax(SyntaxNode syntax) =>
        syntax is MethodDeclarationSyntax;

    // ------------------------------------------------------------
    // Generator / コード生成
    // ------------------------------------------------------------

    // パーサーから受け取ったモデルをクラスごとにグループ化し、ソースファイルを生成する。診断も発行する。
    // Groups parsed mapper models by class, generates one source file per class, and reports diagnostics.
    private static IEnumerable<DiagnosticInfo> SelectDiagnostics(ImmutableArray<Result<MapperMethodModel>> methods) =>
        methods.SelectDiagnostics()
            .Concat(methods.SelectValue().SelectMany(static x => x.Warnings))
            .Concat(FindHintNameCollisions(methods).Values.Select(static x => new DiagnosticInfo(Diagnostics.HintNameCollision, null, GetTypeName(x.Item), GetTypeName(x.Other))))
            .Distinct();

    private static string GetHintName(string ns, string className) =>
        HintNameBuilder.Build(ns, className);

    private static string GetTypeName(MapperMethodModel method) =>
        String.IsNullOrEmpty(method.Namespace) ? method.ClassName : $"{method.Namespace}.{method.ClassName}";

    private static IReadOnlyDictionary<string, (MapperMethodModel Item, MapperMethodModel Other)> FindHintNameCollisions(ImmutableArray<Result<MapperMethodModel>> methods) =>
        HintNameBuilder.FindCollisions(methods.SelectValue(), static x => GetHintName(x.Namespace, x.ClassName));

    private static void Execute(SourceProductionContext context, ClassMethodsModel group)
    {
        context.CancellationToken.ThrowIfCancellationRequested();

        using var builder = new SourceBuilder();
        MapperSourceBuilder.BuildSource(builder, group.Methods);

        context.AddSource(GetHintName(group.Namespace, group.ClassName), builder);
    }
}
