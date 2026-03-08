using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace EveOnline.StaticDataExport.Core;

public static class EveOnlineYamlSerializer
{
    private static readonly ISerializer Serializer;
    private static readonly IDeserializer Deserializer;

    static EveOnlineYamlSerializer()
    {
        Serializer = new SerializerBuilder()
            .Build();
        
        Deserializer = new DeserializerBuilder()
            .WithEnforceNullability()
            .Build();
    }

    public static TOutput Deserialize<TOutput>(string input)
    {
        return Deserializer.Deserialize<TOutput>(input);
    }

    public static string Serialize<TInput>(TInput input)
    {
        return Serializer.Serialize(input);
    }
}