namespace Smart.Mapper.Generator.Tests;

using System.Linq;

// An enum and a number are cast to each other for every number C# casts an enum to, not only the integers. A converter
// class given with [ValueConverter] keeps taking those that are not integers.
public class EnumNumberConversionTests
{
    private static string Source(string source, string target, string attributes = "", string types = "") =>
        $$"""
        #nullable enable
        using Smart.Mapper;
        namespace Test;
        public enum Color { Red = 1, Green = 2 }
        public class Src { public {{source}} Value { get; set; } }
        public class Dst { public {{target}} Value { get; set; } }
        {{types}}
        public static partial class M
        {
            [Mapper]
            {{attributes}}
            public static partial Dst Map(Src src);
        }
        """;

    private static void AssertGenerated(string source, string expected)
    {
        Assert.Empty(GeneratorTestHelper.GetDiagnosticsAll(source).Where(static d => d.Severity >= Microsoft.CodeAnalysis.DiagnosticSeverity.Warning).Select(static d => d.ToString()));
        Assert.Contains("__d.Value = " + expected + ";", GeneratorTestHelper.GetGeneratedSource(source), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("int")]
    [InlineData("float")]
    [InlineData("double")]
    [InlineData("decimal")]
    [InlineData("char")]
    [InlineData("nint")]
    [InlineData("nuint")]
    public void NumberIsCast(string number)
    {
        AssertGenerated(Source("Color", number), $"({number})src.Value");
        AssertGenerated(Source(number, "Color"), "(global::Test.Color)src.Value");
    }

    [Fact]
    public void NullableValueIsCast()
    {
        AssertGenerated(Source("Color?", "double?"), "src.Value is not null ? (double)src.Value.GetValueOrDefault() : null");
        AssertGenerated(Source("decimal?", "Color"), "src.Value is not null ? (global::Test.Color)src.Value.GetValueOrDefault() : default!");
    }

    [Theory]
    [InlineData("public static double ConvertToDouble(Color value) => 0;", "global::Test.Conv.ConvertToDouble(src.Value)")]
    [InlineData("public static TDest Convert<TSrc, TDest>(TSrc source) => throw new System.NotSupportedException();", "global::Test.Conv.Convert<global::Test.Color, double>(src.Value)")]
    public void ConverterClassTakesConversion(string method, string expected) =>
        AssertGenerated(Source("Color", "double", "[ValueConverter(typeof(Conv))]", "public static class Conv { " + method + " }"), expected);

    // C# has no cast between them
    [Theory]
    [InlineData("System.Half")]
    [InlineData("System.Int128")]
    public void NumberWithoutCastIsReported(string number) =>
        Assert.Contains(GeneratorTestHelper.GetDiagnostics(Source("Color", number)), static d => d.Id == "SMP0402");
}
