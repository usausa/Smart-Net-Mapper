namespace Smart.Mapper;

// Names the class the value conversions call, for a method or all of a class, in place of DefaultValueConverter
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method)]
public sealed class ValueConverterAttribute : Attribute
{
    public Type ConverterType { get; }

    public string Method { get; set; } = "Convert";

    public ValueConverterAttribute(Type converterType)
    {
        ConverterType = converterType;
    }
}
