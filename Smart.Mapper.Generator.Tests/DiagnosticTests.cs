namespace Smart.Mapper.Generator.Tests;

using System.Globalization;

using Microsoft.CodeAnalysis;

// Source Generator が正しい診断（SMP0001〜SMP0402）を発行することを検証するテスト。
// Tests that verify the source generator emits the correct diagnostics (SMP0001-SMP0402).
public partial class DiagnosticTests
{
    // ------------------------------------------------------------
    // SMP0001 — [Mapper] を非 partial メソッドに付与 (インスタンスメソッドは可)
    // SMP0001 — [Mapper] applied to a non-partial method (an instance method is allowed)
    // ------------------------------------------------------------

    [Fact]
    public void Smp0001NonPartialMethodEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                public static Dest Map(Src src) => default!;
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public int Value { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0001");
    }

    [Fact]
    public void InstanceMethodEmitsNoDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal partial class Mappers
            {
                [Mapper]
                public partial Dest Map(Src src);
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public int Value { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Empty(diagnostics);
    }

    // ------------------------------------------------------------
    // SMP0003 — パラメーターが不足しているメソッド
    // SMP0003 — method with insufficient parameters
    // ------------------------------------------------------------

    [Fact]
    public void Smp0003NoParametersEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                public static partial void Map();
            }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0003");
    }

    // ------------------------------------------------------------
    // 同じ型のカスタムパラメーターは可
    // Custom parameters of the same type are allowed
    // ------------------------------------------------------------

    [Fact]
    public void CustomParametersOfSameTypeEmitNoDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                public static partial void Map(Src src, Dest dst, string ctx1, string ctx2);
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public int Value { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Empty(diagnostics);
    }

    // ------------------------------------------------------------
    // SMP0101 — 同一ターゲットプロパティへの重複マッピング
    // SMP0101 — duplicate mapping to the same target property
    // ------------------------------------------------------------

    [Fact]
    public void Smp0101DuplicateTargetMappingEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapProperty(nameof(Dest.Value), nameof(Src.A))]
                [MapProperty(nameof(Dest.Value), nameof(Src.B))]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public int A { get; set; } public int B { get; set; } }
            public class Dest { public int Value { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0101");
    }

    // ------------------------------------------------------------
    // SMP0501 — Strict モードで未マッピングの destination プロパティ
    // SMP0501 — unmapped destination property in Strict mode
    // ------------------------------------------------------------

    [Fact]
    public void Smp0501StrictModeUnmappedPropertyEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper(Strict = true)]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public int Value { get; set; } public int Extra { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d =>
            d.Id == "SMP0501" &&
            d.Severity == DiagnosticSeverity.Warning &&
            d.GetMessage(CultureInfo.InvariantCulture).Contains("Extra", StringComparison.Ordinal));
    }

    [Fact]
    public void Smp0501StrictModeAllMappedEmitsNoDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper(Strict = true)]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public int Value { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SMP0501");
    }

    // ------------------------------------------------------------
    // SMP0308 — required プロパティが未マッピング
    // SMP0308 — required property is unmapped
    // ------------------------------------------------------------

    [Fact]
    public void Smp0308UnmappedRequiredPropertyEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                public static partial Dest Map(Src src);
            }

            public class Src { public int Value { get; set; } }
            public class Dest
            {
                public int Value { get; set; }
                public required string Name { get; set; }
            }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d =>
            d.Id == "SMP0308" &&
            d.GetMessage(CultureInfo.InvariantCulture).Contains("Name", StringComparison.Ordinal));
    }

    // ------------------------------------------------------------
    // SMP0302 — コンストラクタ専用プロパティを持つ型（record）で void mapper を使用
    // SMP0302 — void mapper used for a type with constructor-only properties (record)
    // ------------------------------------------------------------

    [Fact]
    public void Smp0302RecordWithVoidMapperEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public int Value { get; set; } public string Name { get; set; } = ""; }
            // record 型はプライマリコンストラクタ経由のマッピングが必要 → void mapper では SMP0302
            // A record type must be mapped via its primary constructor → a void mapper triggers SMP0302
            public record Dest(int Value, string Name);
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0302");
    }

    // ------------------------------------------------------------
    // Culture なしの Format は Invariant で適用
    // A format without Culture applies with the invariant culture
    // ------------------------------------------------------------

    [Fact]
    public void FormatWithoutCultureAppliesWithInvariantCulture()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper(NumberFormat = "N2")]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public double Price { get; set; } }
            public class Dest { public string? Price { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Empty(diagnostics);
        Assert.Contains("ConvertToString(src.Price, global::System.Globalization.CultureInfo.InvariantCulture, \"N2\")", GeneratorTestHelper.GetGeneratedSource(source), StringComparison.Ordinal);
    }

    [Fact]
    public void FormatWithCultureAppliesWithCulture()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper(Culture = "ja-JP", NumberFormat = "N2")]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public double Price { get; set; } }
            public class Dest { public string? Price { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Empty(diagnostics);
        Assert.Contains("ConvertToString(src.Price, __Culture_ja_JP.Value, \"N2\")", GeneratorTestHelper.GetGeneratedSource(source), StringComparison.Ordinal);
    }

    // ------------------------------------------------------------
    // SMP0402 — AllowTypeConverter なしで汎用フォールバック使用
    // SMP0402 — generic fallback used without AllowTypeConverter
    // ------------------------------------------------------------

    [Fact]
    public void Smp0402TypeConverterFallbackEmitsNoDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public MyValueObject Value { get; set; } = default!; }
            public class Dest { public MyValueObject Value { get; set; } = default!; }

            public class MyValueObject { }
            """;

        // MyValueObject → MyValueObject は同型コピーなので診断なし（スペシャライズド不要）
        // MyValueObject → MyValueObject is a same-type copy, so no diagnostic (no specialized converter needed)
        // 異なる型でスペシャライズドが存在しない場合に SMP0402 が発火する
        // SMP0402 fires when the types differ and no specialized converter exists
        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SMP0402");
    }

    [Fact]
    public void Smp0402UnsupportedConversionEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public MyTypeA Value { get; set; } = default!; }
            public class Dest { public MyTypeB Value { get; set; } = default!; }

            public class MyTypeA { }
            public class MyTypeB { }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0402");
    }

    // ------------------------------------------------------------
    // SMP0110 — Converter メソッドのシグネチャ不一致
    // SMP0110 — Converter method signature mismatch
    // ------------------------------------------------------------

    [Fact]
    public void Smp0110InvalidConverterSignatureEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapProperty(nameof(Dest.Name), nameof(Src.Name), Converter = nameof(Convert))]
                public static partial void Map(Src src, Dest dst);

                // 引数が int なのに string を要求 → シグネチャ不一致
                // The argument is int but a string is required → signature mismatch
                private static string Convert(int value) => value.ToString();
            }

            public class Src { public string Name { get; set; } = ""; }
            public class Dest { public string Name { get; set; } = ""; }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0110");
    }

    // ------------------------------------------------------------
    // SMP0201 — MapUsing メソッドのシグネチャ不一致
    // SMP0201 — MapUsing method signature mismatch
    // ------------------------------------------------------------

    [Fact]
    public void Smp0201InvalidMapUsingSignatureEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapUsing(nameof(Dest.Name), nameof(Build))]
                public static partial void Map(Src src, Dest dst);

                // 引数が int → Src ではない → SMP0201
                // The argument is int → not Src → SMP0201
                private static string Build(int x) => x.ToString();
            }

            public class Src { }
            public class Dest { public string Name { get; set; } = ""; }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0201");
    }

    // ------------------------------------------------------------
    // SMP0204 — MapFrom メンバーのシグネチャ不一致
    // SMP0204 — MapFrom member signature mismatch
    // ------------------------------------------------------------

    [Fact]
    public void Smp0204InvalidMapFromSignatureEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapFrom(nameof(Dest.Name), nameof(Build))]
                public static partial void Map(Src src, Dest dst);

                // 引数が int → Src ではない → SMP0204
                // The argument is int → not Src → SMP0204
                private static string Build(int x) => x.ToString();
            }

            public class Src { }
            public class Dest { public string Name { get; set; } = ""; }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0204");
    }

    // ------------------------------------------------------------
    // SMP0305 — コンストラクタパラメーターがソースプロパティに解決できない
    // SMP0305 — constructor parameter cannot be resolved to a source property
    // ------------------------------------------------------------

    [Fact]
    public void Smp0305UnresolvedConstructorParameterEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                public static partial Dest Map(Src src);
            }

            public class Src { public int Value { get; set; } }
            public record Dest(int Value, string Name);
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d =>
            d.Id == "SMP0305" &&
            d.GetMessage(CultureInfo.InvariantCulture).Contains("Name", StringComparison.Ordinal));
    }

    [Fact]
    public void Smp0305AllConstructorParametersResolvedEmitsNoDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                public static partial Dest Map(Src src);
            }

            public class Src { public int Value { get; set; } public string Name { get; set; } = ""; }
            public record Dest(int Value, string Name);
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SMP0305");
    }

    // コンストラクタパラメーター名が source 以外 (src / input) でも正しく生成されることを確認
    // Verifies correct generation even when the constructor parameter name is not "source" (src / input)
    [Fact]
    public void ConstructorMappingNonDefaultParameterNameCompilesWithoutError()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                public static partial Dest Map(Src src);

                [Mapper]
                public static partial Dest MapFromInput(Src input);
            }

            public class Src { public int Value { get; set; } public string Name { get; set; } = ""; }
            public record Dest(int Value, string Name);
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnosticsAll(source);

        Assert.DoesNotContain(diagnostics, d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
    }

    // ------------------------------------------------------------
    // SMP0206 — [MapCollection]/[MapNested] のソースプロパティ名が typo
    // SMP0206 — source property name in [MapCollection]/[MapNested] is a typo
    // ------------------------------------------------------------

    [Fact]
    public void Smp0206MapCollectionUnresolvedSourcePropertyEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;
            using System.Collections.Generic;

            internal static partial class Mappers
            {
                [Mapper]
                [MapCollection("Items", "ItemsTypo", Mapper = nameof(MapItem))]
                public static partial Dest Map(Src src);

                private static DestItem MapItem(SrcItem item) => new DestItem { Value = item.Value };
            }

            public class SrcItem { public int Value { get; set; } }
            public class DestItem { public int Value { get; set; } }
            public class Src { public List<SrcItem> Items { get; set; } = new(); }
            public class Dest { public List<DestItem> Items { get; set; } = new(); }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0206");
    }

    [Fact]
    public void Smp0206MapNestedUnresolvedSourcePropertyEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapNested("Child", "ChildTypo", Mapper = nameof(MapChild))]
                public static partial Dest Map(Src src);

                private static DestChild MapChild(SrcChild c) => new DestChild { Value = c.Value };
            }

            public class SrcChild { public int Value { get; set; } }
            public class DestChild { public int Value { get; set; } }
            public class Src { public SrcChild Child { get; set; } = new(); }
            public class Dest { public DestChild Child { get; set; } = new(); }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0206");
    }

    // ------------------------------------------------------------
    // SMP0207 — [MapCollection]/[MapNested] のターゲットプロパティ名が typo
    // SMP0207 — target property name in [MapCollection]/[MapNested] is a typo
    // ------------------------------------------------------------

    [Fact]
    public void Smp0207MapCollectionUnresolvedTargetPropertyEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;
            using System.Collections.Generic;

            internal static partial class Mappers
            {
                [Mapper]
                [MapCollection("ItemsTypo", "Items", Mapper = nameof(MapItem))]
                public static partial Dest Map(Src src);

                private static DestItem MapItem(SrcItem item) => new DestItem { Value = item.Value };
            }

            public class SrcItem { public int Value { get; set; } }
            public class DestItem { public int Value { get; set; } }
            public class Src { public List<SrcItem> Items { get; set; } = new(); }
            public class Dest { public List<DestItem> Items { get; set; } = new(); }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0207");
    }

    [Fact]
    public void Smp0207MapNestedUnresolvedTargetPropertyEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapNested("ChildTypo", "Child", Mapper = nameof(MapChild))]
                public static partial Dest Map(Src src);

                private static DestChild MapChild(SrcChild c) => new DestChild { Value = c.Value };
            }

            public class SrcChild { public int Value { get; set; } }
            public class DestChild { public int Value { get; set; } }
            public class Src { public SrcChild Child { get; set; } = new(); }
            public class Dest { public DestChild Child { get; set; } = new(); }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0207");
    }

    // ------------------------------------------------------------
    // SMP0203 — [MapFrom] のターゲットプロパティ名が typo
    // SMP0203 — target property name in [MapFrom] is a typo
    // ------------------------------------------------------------

    [Fact]
    public void Smp0203MapFromUnresolvedTargetPropertyEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapFrom("NameTypo", nameof(Build))]
                public static partial void Map(Src src, Dest dst);

                private static string Build(Src s) => s.Name;
            }

            public class Src { public string Name { get; set; } = ""; }
            public class Dest { public string Name { get; set; } = ""; }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d =>
            d.Id == "SMP0203" &&
            d.GetMessage(CultureInfo.InvariantCulture).Contains("NameTypo", StringComparison.Ordinal));
    }

    // ------------------------------------------------------------
    // SMP0210 — [MapCollection] のソースプロパティがコレクション型でない
    // SMP0210 — source property in [MapCollection] is not a collection type
    // ------------------------------------------------------------

    [Fact]
    public void Smp0210MapCollectionSourceNotCollectionEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapCollection("Items", "Name", Mapper = nameof(MapItem))]
                public static partial Dest Map(Src src);

                private static DestItem MapItem(string s) => new DestItem { Value = s };
            }

            public class Src { public string Name { get; set; } = ""; }
            public class DestItem { public string Value { get; set; } = ""; }
            public class Dest { public System.Collections.Generic.List<DestItem> Items { get; set; } = new(); }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0210");
    }

    // ------------------------------------------------------------
    // SMP0211 — [MapCollection] のターゲットプロパティがコレクション型でない
    // SMP0211 — target property in [MapCollection] is not a collection type
    // ------------------------------------------------------------

    [Fact]
    public void Smp0211MapCollectionTargetNotCollectionEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;
            using System.Collections.Generic;

            internal static partial class Mappers
            {
                [Mapper]
                [MapCollection("Name", "Items", Mapper = nameof(MapItem))]
                public static partial Dest Map(Src src);

                private static string MapItem(SrcItem s) => s.Value;
            }

            public class SrcItem { public string Value { get; set; } = ""; }
            public class Src { public List<SrcItem> Items { get; set; } = new(); }
            public class Dest { public string Name { get; set; } = ""; }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0211");
    }

    // ------------------------------------------------------------
    // SMP0106 / SMP0107 — BeforeMap / AfterMap シグネチャ不一致
    // SMP0106 / SMP0107 — BeforeMap / AfterMap signature mismatch
    // ------------------------------------------------------------

    [Fact]
    public void Smp0106InvalidBeforeMapSignatureEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [BeforeMap(nameof(Before))]
                public static partial void Map(Src src, Dest dst);

                // 引数の型が不一致
                // The argument type does not match
                private static void Before(int x, Dest dst) { }
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public int Value { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0106");
    }

    [Fact]
    public void Smp0107InvalidAfterMapSignatureEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [AfterMap(nameof(After))]
                public static partial void Map(Src src, Dest dst);

                // 引数の型が不一致
                // The argument type does not match
                private static void After(int x, Dest dst) { }
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public int Value { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0107");
    }

    // ------------------------------------------------------------
    // SMP0111 — Converter 戻り値型不一致
    // SMP0111 — Converter return type mismatch
    // ------------------------------------------------------------

    [Fact]
    public void Smp0111ConverterReturnTypeMismatchEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapProperty(nameof(Dest.Name), nameof(Src.Name), Converter = nameof(Convert))]
                public static partial void Map(Src src, Dest dst);

                // 引数型は合うが戻り値が int（target は string）
                // Argument type matches but the return type is int (target is string)
                private static int Convert(string value) => value.Length;
            }

            public class Src { public string Name { get; set; } = ""; }
            public class Dest { public string Name { get; set; } = ""; }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0111");
    }

    // ------------------------------------------------------------
    // SMP0112 — MapCondition シグネチャ不一致
    // SMP0112 — MapCondition signature mismatch
    // ------------------------------------------------------------

    [Fact]
    public void Smp0112InvalidPropertyConditionSignatureEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapCondition(nameof(Dest.Name), nameof(ShouldMap))]
                public static partial void Map(Src src, Dest dst);

                // 引数の型が不一致（string ではなく int を受け取る）
                // The argument type does not match (receives int instead of string)
                private static bool ShouldMap(int value) => value > 0;
            }

            public class Src { public string Name { get; set; } = ""; }
            public class Dest { public string Name { get; set; } = ""; }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0112");
    }

    // ------------------------------------------------------------
    // SMP0202 — MapUsing の静的メソッド戻り値型不一致
    // SMP0202 — MapUsing static method return type mismatch
    // ------------------------------------------------------------

    [Fact]
    public void Smp0202MapUsingReturnTypeMismatchEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapUsing(nameof(Dest.Name), nameof(Build))]
                public static partial void Map(Src src, Dest dst);

                // 引数型は合うが戻り値が int（target は string）
                // Argument type matches but the return type is int (target is string)
                private static int Build(Src s) => s.Value;
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public string Name { get; set; } = ""; }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0202");
    }

    // ------------------------------------------------------------
    // SMP0204 / SMP0205 — MapFrom のソースメソッド未解決・戻り値型不一致
    // SMP0204 / SMP0205 — MapFrom source method unresolved / return type mismatch
    // ------------------------------------------------------------

    [Fact]
    public void Smp0204MapFromSourceMethodNotFoundEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapFrom(nameof(Dest.Count), "NonExistentMethod")]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { }
            public class Dest { public int Count { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0204");
    }

    [Fact]
    public void Smp0205MapFromSourceMethodReturnTypeMismatchEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapFrom(nameof(Dest.Count), "GetName")]
                public static partial void Map(Src src, Dest dst);
            }

            // GetName() は string を返すが target は int
            // GetName() returns string but the target is int
            public class Src { public string GetName() => "name"; }
            public class Dest { public int Count { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0205");
    }

    [Fact]
    public void Smp0205MapFromPropertyTypeMismatchFormatsMessage()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapFrom(nameof(Dest.Count), "Name")]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public string Name { get; set; } = ""; }
            public class Dest { public int Count { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        var diagnostic = Assert.Single(diagnostics, static d => d.Id == "SMP0205");
        Assert.Equal(
            "[MapFrom] member type does not match. method=[Map], member=[Name], expected=[int], actual=[string]",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    // ------------------------------------------------------------
    // SMP0213 / SMP0214 — MapCollection / MapNested のマッパーメソッド不一致
    // SMP0213 / SMP0214 — MapCollection / MapNested mapper method mismatch
    // ------------------------------------------------------------

    [Fact]
    public void Smp0213MapCollectionInvalidMapperMethodEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;
            using System.Collections.Generic;

            internal static partial class Mappers
            {
                [Mapper]
                [MapCollection("Items", "Items", Mapper = "NonExistentMapper")]
                public static partial Dest Map(Src src);
            }

            public class SrcItem { public int Value { get; set; } }
            public class DestItem { public int Value { get; set; } }
            public class Src { public List<SrcItem> Items { get; set; } = new(); }
            public class Dest { public List<DestItem> Items { get; set; } = new(); }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0213");
    }

    [Fact]
    public void Smp0214MapNestedInvalidMapperMethodEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapNested("Child", "Child", Mapper = "NonExistentMapper")]
                public static partial Dest Map(Src src);
            }

            public class SrcChild { public int Value { get; set; } }
            public class DestChild { public int Value { get; set; } }
            public class Src { public SrcChild Child { get; set; } = new(); }
            public class Dest { public DestChild Child { get; set; } = new(); }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0214");
    }

    // ------------------------------------------------------------
    // SMP0403 — MapExpression 内のリフレクション使用
    // SMP0403 — reflection used inside MapExpression
    // ------------------------------------------------------------

    [Fact]
    public void Smp0403MapExpressionWithReflectionEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapExpression("Name", "System.Activator.CreateInstance(typeof(string))?.ToString()")]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public string? Name { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d =>
            d.Id == "SMP0403" &&
            d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
    }

    // ------------------------------------------------------------
    // SMP0108 — [MapProperty] のソースプロパティ名が typo
    // SMP0108 — source property name in [MapProperty] is a typo
    // ------------------------------------------------------------

    [Fact]
    public void Smp0108MapPropertyUnresolvedSourcePropertyEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapProperty("Name", "ValueTypo")]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public string? Name { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0108");
    }

    // ドット記法のソースパスが解決できない場合も同じ診断となる。
    // An unresolvable dotted source path reports the same diagnostic.
    [Fact]
    public void Smp0108MapPropertyUnresolvedNestedSourcePathEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapProperty("Name", "Child.ValueTypo")]
                public static partial void Map(Src src, Dest dst);
            }

            public class SrcChild { public int Value { get; set; } }
            public class Src { public SrcChild Child { get; set; } = new(); }
            public class Dest { public string? Name { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0108");
    }

    // Source を省略した場合はターゲット名がソース名として扱われるため、
    // When Source is omitted the target name is used as the source name, so a destination-only
    // ソース側に存在しない名前であれば同じく報告される。
    // property name is reported the same way.
    [Fact]
    public void Smp0108MapPropertyOmittedSourceNotOnSourceTypeEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapProperty("Name")]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public string? Name { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0108");
    }

    // ------------------------------------------------------------
    // SMP0102 — [MapProperty] のターゲットプロパティ名が typo、または代入不可
    // SMP0102 — target property name in [MapProperty] is a typo, or is not assignable
    // ------------------------------------------------------------

    [Fact]
    public void Smp0102MapPropertyUnresolvedTargetPropertyEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapProperty("NameTypo", "Value")]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public string? Name { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0102");
    }

    // セッターが無くコンストラクタでも代入されないターゲットは代入不可として報告される。
    // A target with no setter that no constructor assigns is reported as not assignable.
    [Fact]
    public void Smp0102MapPropertyUnassignableTargetPropertyEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapProperty("Name", "Value")]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public int Value { get; set; } }
            public class Dest { public string? Name { get; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0102");
    }

    // コンストラクタ引数との照合は引数バインドと同じ規則で行うため、既定（Ordinal）では
    // Matching against constructor parameters follows the argument-binding rules, so under the
    // 大小文字違いのターゲットは受理されず SMP0102 で報告される（無言破棄の防止）。
    // default (Ordinal) comparison a miscased target is rejected instead of silently dropped.
    [Fact]
    public void Smp0102MapPropertyMiscasedConstructorTargetEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapProperty("VALUE", "Other")]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public int Other { get; set; } public int Value { get; set; } }
            public class Dest
            {
                public Dest(int value) { Value = value; }
                public int Value { get; set; }
            }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0102");
    }

    // 基底インターフェイスから継承したメンバーへのドット記法ソースパスは解決できる。
    // A dotted source path through a member inherited from a base interface resolves.
    [Fact]
    public void Smp0108InterfaceInheritedMemberDoesNotEmitDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapProperty("Total", "Items.Count")]
                public static partial void Map(Src src, Dest dst);
            }

            public class Src { public System.Collections.Generic.IReadOnlyList<int> Items { get; set; } = System.Array.Empty<int>(); }
            public class Dest { public int Total { get; set; } }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Empty(diagnostics);
    }

    // ------------------------------------------------------------
    // SMP0306 — コンストラクタ経由で代入されるターゲットに文ベースのオプションを指定
    // SMP0306 — statement-based options applied to a constructor-assigned target
    // ------------------------------------------------------------

    [Fact]
    public void Smp0306MapConditionOnConstructorParameterEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapCondition("Value", nameof(Cond))]
                public static partial Dest Map(Src src);

                private static bool Cond(int v) => v > 0;
            }

            public class Src { public int Value { get; set; } }
            public record Dest(int Value);
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0306");
    }

    [Fact]
    public void Smp0306NullBehaviorSkipOnConstructorParameterEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapProperty("Value", NullBehavior = NullBehavior.Skip)]
                public static partial Dest Map(Src src);
            }

            public class Src { public int? Value { get; set; } }
            public record Dest(int Value);
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0306");
    }

    // オブジェクト初期化子で代入される init 専用メンバーへの条件指定も SMP0306 となる。
    // A condition on an init-only member assigned via the object initializer is also SMP0306.
    [Fact]
    public void Smp0306MapConditionOnInitOnlyInitializerTargetEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapCondition("Number", nameof(Cond))]
                public static partial Dest Map(Src src);

                private static bool Cond(int v) => v > 0;
            }

            public class Src { public int Id { get; set; } public int Number { get; set; } }
            public class Dest
            {
                public Dest(int id) { Id = id; }
                public int Id { get; }
                public int Number { get; init; }
            }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0306");
    }

    // ------------------------------------------------------------
    // SMP0304 — コンストラクタ引数となるメンバーへの [MapIgnore]
    // SMP0304 — [MapIgnore] on a member assigned through a constructor
    // ------------------------------------------------------------

    [Fact]
    public void Smp0304MapIgnoreOnConstructorParameterEmitsDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapIgnore("Value")]
                public static partial Dest Map(Src src);
            }

            public class Src { public int Value { get; set; } }
            public record Dest(int Value);
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0304");
    }

    // セッターが無くてもコンストラクタで代入されるターゲットは報告しない。
    // A target with no setter is not reported when a constructor assigns it.
    [Fact]
    public void Smp0102MapPropertyConstructorAssignedTargetEmitsNoDiagnostic()
    {
        const string source = """
            using Smart.Mapper;

            internal static partial class Mappers
            {
                [Mapper]
                [MapProperty("Name", "Value")]
                public static partial Dest Map(Src src);
            }

            public class Src { public int Value { get; set; } }
            public class Dest
            {
                public int Name { get; }
                public Dest(int name) { Name = name; }
            }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SMP0102");
    }

    // 解決できないソースを指定した明示マッピングは、名前一致で代替せず SMP0108 で報告する。
    // An explicit mapping with an unresolvable source is reported as SMP0108 rather than silently
    // falling back to name matching, even when a same-named source property happens to exist.
    [Fact]
    public void Smp0108UnresolvableExplicitRenameEmitsDiagnostic()
    {
        var source = """
            using Smart.Mapper;
            namespace Test;
            public class Src { public int Value { get; set; } }
            public class Dst
            {
                public int Value { get; }
                public Dst(int value) { Value = value; }
            }
            public partial class M
            {
                [Mapper]
                [MapProperty("Value", "NoSuchSource")]
                public static partial Dst Map(Src src);
            }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);
        Assert.Contains(diagnostics, d => d.Id == "SMP0108");
    }

    // 綴り違いで同一メンバーを二重指定した場合は重複として検出される。
    // Two attributes naming the same member with different casing are detected as duplicates.
    [Fact]
    public void Smp0101DuplicateTargetIsDetectedAcrossCasingEmitsDiagnostic()
    {
        var source = """
            using Smart.Mapper;
            using System;
            namespace Test;
            public class Src { public int A { get; set; } public int B { get; set; } }
            public class Dst { public int Value { get; set; } }
            public partial class M
            {
                [Mapper(NameComparison = StringComparison.OrdinalIgnoreCase)]
                [MapProperty("Value", "A")]
                [MapProperty("value", "B")]
                public static partial Dst Map(Src src);
            }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0101");
    }

    // 既定（Ordinal）ではターゲット側の大小文字違いも従来どおり診断となる。
    // Under the default comparison a target-side case mismatch is still diagnosed.
    [Fact]
    public void Smp0102DefaultComparisonStillRejectsTargetCaseMismatchEmitsDiagnostic()
    {
        var source = """
            using Smart.Mapper;
            namespace Test;
            public class Src { public int Other { get; set; } }
            public class Dst { public int Value { get; set; } }
            public partial class M
            {
                [Mapper]
                [MapProperty("value", "Other")]
                public static partial Dst Map(Src src);
            }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0102");
    }

    // 既定（Ordinal）では大小文字違いは解決されず、従来どおり診断となる。
    // Under the default (Ordinal) comparison a case difference stays unresolved and is diagnosed.
    [Fact]
    public void Smp0206DefaultComparisonStillRejectsCaseMismatchEmitsDiagnostic()
    {
        var source = """
            using Smart.Mapper;
            namespace Test;
            public class SrcC { public int X { get; set; } }
            public class DstC { public int X { get; set; } }
            public class Src { public SrcC? child { get; set; } }
            public class Dst { public DstC? Child { get; set; } }
            public partial class M
            {
                [Mapper]
                [MapNested("Child", Mapper = nameof(MapChild))]
                public static partial Dst Map(Src src);
                [Mapper]
                public static partial DstC MapChild(SrcC s);
            }
            """;

        var diagnostics = GeneratorTestHelper.GetDiagnostics(source);

        Assert.Contains(diagnostics, d => d.Id == "SMP0206");
    }
}
