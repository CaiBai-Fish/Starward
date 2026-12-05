using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.JsonConverter;

/// <summary>
/// 部分米游社接口会把数值字段返回为字符串，此转换器同时接受数字和字符串。
/// </summary>
internal class FlexibleDoubleJsonConverter : JsonConverter<double>
{

    public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.Number => reader.TryGetDouble(out double value) ? value : 0,
            JsonTokenType.String => double.TryParse(reader.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : 0,
            _ => 0,
        };
    }


    public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }

}
