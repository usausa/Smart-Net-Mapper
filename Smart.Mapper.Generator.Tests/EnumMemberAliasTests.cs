namespace Smart.Mapper.Generator.Tests;

// Of the members of an enum with the same value, the one the target enum has a member of the same name for is mapped,
// and not the first one declared, for which there may be none.
public class EnumMemberAliasTests
{
    private static string Source(string mapper) =>
        $$"""
        #nullable enable
        using Smart.Mapper;
        namespace Test;
        public enum Color { Grey = 1, Gray = 1, Blue = 2, Navy = 2, Red = 3 }
        public enum Shade { Gray = 10, Blue = 20, Navy = 30, Red = 40 }
        public class Src { public Color Color { get; set; } }
        public class Dst { public Shade Color { get; set; } }
        public class TextDst { public string Color { get; set; } = ""; }
        public static partial class M { {{mapper}} }
        """;

    [Fact]
    public void MemberOfTargetNameIsMapped()
    {
        var source = Source("[Mapper(Strict = true)] public static partial Dst Map(Src src);");

        Assert.DoesNotContain(GeneratorTestHelper.GetDiagnosticsAll(source), static d => d.Severity >= Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
        var generated = GeneratorTestHelper.GetGeneratedSource(source);
        Assert.Contains("global::Test.Color.Gray => global::Test.Shade.Gray,", generated, StringComparison.Ordinal);
        Assert.Contains("global::Test.Color.Blue => global::Test.Shade.Blue,", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("Grey", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("Navy", generated, StringComparison.Ordinal);
    }

    // A string has no names to match, so the first one declared stays
    [Fact]
    public void StringTargetTakesFirstMember()
    {
        var generated = GeneratorTestHelper.GetGeneratedSource(Source("[Mapper] public static partial TextDst Map(Src src);"));

        Assert.Contains("global::Test.Color.Grey => \"Grey\",", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("Gray", generated, StringComparison.Ordinal);
    }
}
