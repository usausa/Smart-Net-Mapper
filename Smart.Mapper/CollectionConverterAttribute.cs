namespace Smart.Mapper;

// Names the class whose methods build the target collections of MapCollection, for a method or all of a class
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method)]
public sealed class CollectionConverterAttribute : Attribute
{
    public Type ConverterType { get; }

    public CollectionConverterAttribute(Type converterType)
    {
        ConverterType = converterType;
    }
}
