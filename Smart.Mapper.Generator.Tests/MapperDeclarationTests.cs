namespace Smart.Mapper.Generator.Tests;

using System.Linq;

// What the implementation repeats of the defining declaration, or leaves to it.
public class MapperDeclarationTests
{
    private const string Types =
        """
        #nullable enable
        using System.Collections.Generic;
        using System.Runtime.CompilerServices;
        using Smart.Mapper;
        namespace Test;
        public class Src { public int Value { get; set; } }
        public class Dst { public int Value { get; set; } }

        """;

    private static string Build(string source)
    {
        Assert.Empty(GeneratorTestHelper.GetDiagnosticsAll(source).Where(static d => d.Severity >= Microsoft.CodeAnalysis.DiagnosticSeverity.Warning).Select(static d => d.ToString()));
        return GeneratorTestHelper.GetGeneratedSource(source);
    }

    // [MethodImpl] can be on one of the two only (CS0579)
    [Fact]
    public void MethodImplOfDeclarationIsKept()
    {
        var generated = Build(Types + "public static partial class M { [Mapper][MethodImpl(MethodImplOptions.NoInlining)] public static partial Dst Map(Src src); }");

        Assert.DoesNotContain("MethodImpl", generated, StringComparison.Ordinal);
    }

    // An override can write no other constraints than class, struct and default (CS0460), which tell what T? is
    [Fact]
    public void OverrideRepeatsConstraintKindOnly()
    {
        var generated = Build(Types +
            """
            public abstract class Base
            {
                public abstract Dst Map<T, TClass, TBase, TStruct>(Src src, T? a, TClass? b, TBase? c, TStruct? d)
                    where T : IEnumerable<int> where TClass : class, new() where TBase : Src where TStruct : struct;
            }
            public partial class M : Base
            {
                [Mapper]
                public override partial Dst Map<T, TClass, TBase, TStruct>(Src src, T? a, TClass? b, TBase? c, TStruct? d)
                    where T : default where TClass : class where TBase : class where TStruct : struct;
            }
            """);

        Assert.Contains(" where T : default where TClass : class where TBase : class where TStruct : struct", generated, StringComparison.Ordinal);
    }
}
