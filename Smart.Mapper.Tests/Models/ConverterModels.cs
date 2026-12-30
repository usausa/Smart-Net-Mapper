namespace Smart.Mapper.Models;

public class ConverterSource
{
    public int Value { get; set; }
    public string Text { get; set; } = default!;
}

public class ConverterDestination
{
    public string ConvertedValue { get; set; } = default!;
    public string FormattedText { get; set; } = default!;
}

public class CustomConverterSource
{
    public int IntValue { get; set; }
    public string StringValue { get; set; } = default!;
}

public class CustomConverterDestination
{
    public string IntValue { get; set; } = default!;
    public int StringValue { get; set; }
}

public static class TestCustomConverter
{
    public static TDestination Convert<TSource, TDestination>(TSource source)
    {
        if ((typeof(TSource) == typeof(int)) && (typeof(TDestination) == typeof(string)))
        {
            var value = (int)(object)source!;
            return (TDestination)(object)$"PREFIX_{value}";
        }

        if ((typeof(TSource) == typeof(string)) && (typeof(TDestination) == typeof(int)))
        {
            var value = (string)(object)source!;
            if (value.StartsWith("NUM_", StringComparison.Ordinal))
            {
                return (TDestination)(object)Int32.Parse(value[4..], System.Globalization.CultureInfo.InvariantCulture);
            }
            return (TDestination)(object)Int32.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        }

        return DefaultValueConverter.Convert<TSource, TDestination>(source);
    }
}

public class SpecializedConverterSource
{
    public string StringValue { get; set; } = default!;
    public int IntValue { get; set; }
    public double DoubleValue { get; set; }
}

public class SpecializedConverterDestination
{
    public int StringValue { get; set; }
    public string IntValue { get; set; } = default!;
    public decimal DoubleValue { get; set; }
}

public static class SpecializedConverter
{
    public static int ConvertToInt32(string source)
    {
        return Int32.Parse(source, System.Globalization.CultureInfo.InvariantCulture) + 1000;
    }

    public static string ConvertToString(int source)
    {
        return $"SPEC_{source}";
    }

    public static TDestination Convert<TSource, TDestination>(TSource source)
    {
        return DefaultValueConverter.Convert<TSource, TDestination>(source);
    }
}

// Value converter whose culture overload takes the culture by ref readonly
public class CultureReferenceSource
{
    public decimal Amount { get; set; }
}

public class CultureReferenceDestination
{
    public string Amount { get; set; } = default!;
}

internal static class CultureReferenceConverter
{
    public static string ConvertToString(decimal source) => source.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public static string ConvertToString(decimal source, ref readonly System.Globalization.CultureInfo culture, string? format) =>
        $"{source.ToString(format, culture)} ({culture.Name})";

    public static TDestination Convert<TSource, TDestination>(TSource source) => DefaultValueConverter.Convert<TSource, TDestination>(source);
}

// A converter class whose specialized method is obsolete as an error, which gives way to its generic method
public class ObsoleteConverterSource
{
    public int Amount { get; set; }
}

public class ObsoleteConverterDestination
{
    public string Amount { get; set; } = default!;
}

public static class ObsoleteSpecializedConverter
{
    [Obsolete("Use Convert", true)]
    public static string ConvertToString(int source) => $"specialized {source}";

    public static TDestination Convert<TSource, TDestination>(TSource source) =>
        DefaultValueConverter.Convert<string, TDestination>("generic " + DefaultValueConverter.Convert<TSource, string>(source));
}
