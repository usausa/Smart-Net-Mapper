namespace Smart.Mapper.Generator.Tests;

using System.Collections.Generic;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Smart.Mapper;

using SourceGenerateHelper.Testing;

internal static class GeneratorTestHelper
{
    private static GeneratorTestRunner Runner => GeneratorTestRunner
        .For<MapperGenerator>()
        .WithReference(typeof(MapperAttribute).Assembly)
        .WithDiagnosticPrefix("SMP")
        .WithLanguageVersion(LanguageVersion.CSharp14);

    public static IReadOnlyList<Diagnostic> GetDiagnostics(string source) => Runner.GetDiagnostics(source);

    public static IReadOnlyList<Diagnostic> GetDiagnosticsAll(string source) => Runner.GetDiagnosticsAll(source);

    public static string GetGeneratedSource(string source) => Runner.GetGeneratedSource(source);

    public static GeneratorTestResult Run(string source) => Runner.VerifyCompiles(false).Run(source);

    public static IReadOnlyList<string> GetConsoleProblemIds(string source) =>
        [.. Runner.WithOutputKind(OutputKind.ConsoleApplication).GetProblems(source).Select(static x => x.Id)];

    public static IReadOnlyList<string> GetProblemIdsWithoutImplementationOutput(string source) =>
        [.. Runner.WithDisabledOutputs(IncrementalGeneratorOutputKind.Implementation).GetProblems(source).Select(static x => x.Id)];

    public static IncrementalRunResult RunIncremental(string source, string addedSource) =>
        Runner.WithTracking().RunIncremental(source, addedSource);

    public static IncrementalRunResult RunIncrementalEdit(string source, string editedSource) =>
        Runner.WithTracking().RunIncrementalEdit(source, editedSource);

    public static (GeneratorDriver Driver, Compilation Compilation) CreateTrackingDriver(string source) =>
        Runner.WithTracking().CreateDriver(source);
}
