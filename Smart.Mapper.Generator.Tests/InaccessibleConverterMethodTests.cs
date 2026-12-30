namespace Smart.Mapper.Generator.Tests;

using System.Linq;

// A method of a converter class the mapper class cannot call is not one the conversions find, so another takes over or
// SMP0110 is reported, where the generated code called it (CS0122). One nested in the mapper class can be called.
public class InaccessibleConverterMethodTests
{
    private const string Generic = "public static TDest Convert<TSrc, TDest>(TSrc source) => throw new System.NotSupportedException();";

    private static string Source(string converter, string attributes, string members = "") =>
        $$"""
        #nullable enable
        using System;
        using System.Collections.Generic;
        using Smart.Mapper;
        namespace Test;
        public class Src { public int Value { get; set; } public List<int>? Items { get; set; } }
        public class Dst { public string? Value { get; set; } public List<string>? Items { get; set; } }
        {{converter}}
        public static partial class M
        {
            [Mapper]
            {{attributes}}
            public static partial Dst Map(Src src);
            private static string MapItem(int value) => "";
            {{members}}
        }
        """;

    private static List<string> ProblemIds(string source) =>
        [.. GeneratorTestHelper.GetDiagnosticsAll(source).Where(static d => (d.Severity >= Microsoft.CodeAnalysis.DiagnosticSeverity.Warning) && (d.Id != "CS8795")).Select(static d => d.Id).Distinct()];

    [Theory]
    [InlineData("static class Conv { private static string ConvertToString(int value) => \"\"; " + Generic + " }", "[ValueConverter(typeof(Conv))][MapIgnore(\"Items\")]", "", "global::Test.Conv.Convert<int, string>(src.Value)")]
    [InlineData("", "[ValueConverter(typeof(Conv))][MapIgnore(\"Items\")]", "private static class Conv { internal static string ConvertToString(int value) => \"\"; }", "global::Test.M.Conv.ConvertToString(src.Value)")]
    public void CallableMethodIsUsed(string converter, string attributes, string members, string expected)
    {
        var source = Source(converter, attributes, members);

        Assert.Empty(ProblemIds(source));
        Assert.Contains("__d.Value = " + expected + ";", GeneratorTestHelper.GetGeneratedSource(source), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("static class Conv { private static TDest Convert<TSrc, TDest>(TSrc source) => default!; }", "[ValueConverter(typeof(Conv))][MapIgnore(\"Items\")]")]
    [InlineData("static class Conv { public static string ConvertToString(int value) => \"\"; private static string ConvertToString(int value, IFormatProvider provider, string? format) => \"\"; }", "[ValueConverter(typeof(Conv))][MapProperty(\"Value\", \"Value\", NumberFormat = \"N0\")][MapIgnore(\"Items\")]")]
    [InlineData("static class Conv { private static List<TDest>? ToList<TSrc, TDest>(IEnumerable<TSrc>? source, Func<TSrc, TDest> mapper) => null; }", "[CollectionConverter(typeof(Conv))][MapCollection(\"Items\", \"Items\", Mapper = nameof(MapItem))][MapIgnore(\"Value\")]")]
    [InlineData("file static class Conv { public static string ConvertToString(int value) => \"\"; }", "[ValueConverter(typeof(Conv))][MapIgnore(\"Items\")]")]
    [InlineData("file static class Conv { public static List<TDest>? ToList<TSrc, TDest>(IEnumerable<TSrc>? source, Func<TSrc, TDest> mapper) => null; }", "[CollectionConverter(typeof(Conv))][MapCollection(\"Items\", \"Items\", Mapper = nameof(MapItem))][MapIgnore(\"Value\")]")]
    public void MethodNotCallableIsReported(string converter, string attributes) =>
        Assert.Equal(["SMP0110"], ProblemIds(Source(converter, attributes)));
}
