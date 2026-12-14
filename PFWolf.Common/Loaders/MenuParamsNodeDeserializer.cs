using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.Serialization;

namespace PFWolf.Loaders;

/// <summary>
/// A menudefs component's params (ComponentEntry.Params, the only List of Dictionary of string
/// to string the YAML is read as) written either way: one mapping (`params: { x: 68, y: 52 }`)
/// or menudefs' first form, a list of one-key mappings (`- x: 68`). A mapping is read as that
/// list, a key each in its order, so everything after reads them the same.
/// </summary>
public class MenuParamsNodeDeserializer : INodeDeserializer
{
    public bool Deserialize(IParser reader, Type expectedType, Func<IParser, Type, object?> nestedObjectDeserializer, out object? value, ObjectDeserializer rootDeserializer)
    {
        if (expectedType != typeof(List<Dictionary<string, string>>) || !reader.Accept<MappingStart>(out _))
        {
            value = null;
            return false;
        }

        var mapping = new List<Dictionary<string, string>>();
        reader.Consume<MappingStart>();
        while (!reader.TryConsume<MappingEnd>(out _))
        {
            var key = (string?)nestedObjectDeserializer(reader, typeof(string)) ?? "";
            var item = (string?)nestedObjectDeserializer(reader, typeof(string)) ?? "";
            mapping.Add(new Dictionary<string, string> { [key] = item });
        }
        value = mapping;
        return true;
    }
}
