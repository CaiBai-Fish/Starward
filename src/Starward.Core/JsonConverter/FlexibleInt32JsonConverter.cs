using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.JsonConverter;

/// <summary>
/// 部分米游社接口会把数字字段返回为字符串，此转换器同时接受数字和字符串。
/// </summary>
internal class FlexibleInt32JsonConverter : JsonConverter<int>
{

    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.Number => reader.TryGetInt32(out int value) ? value : 0,
            JsonTokenType.String => int.TryParse(reader.GetString(), out int value) ? value : 0,
            _ => 0,
        };
    }


    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }

}
