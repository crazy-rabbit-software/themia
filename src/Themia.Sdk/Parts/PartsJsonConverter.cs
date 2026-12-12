using System.Text.Json;
using System.Text.Json.Serialization;
using Themia.Core.Widgets;

namespace Themia.Sdk.Parts;

/// <summary>
/// [S-19005] A list of parts on the wire: each member's camelCase name (<c>["album", "next"]</c>), the one shape of every
/// kind's parts. Reading never throws (a throw would refuse the whole state file): an unknown name, a number or any other
/// token in the list reads as an undefined value that the repair (<see cref="PartRules.Repair{TPart, TTable}"/>) drops with a
/// note; a value that is no list reads as one such value (none hidden, a note). Generic and attribute-made, so the source-generated contexts build
/// it under Native AOT as they build <see cref="StyleJsonConverter{T}"/>.
/// </summary>
public sealed class PartsJsonConverter<TPart> : JsonConverter<List<TPart>>
    where TPart : struct, Enum
{
    public override List<TPart> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var read = new List<TPart>();
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            reader.Skip();
            read.Add(WidgetStyles.FromInt<TPart>(StyleJson.Unknown));
            return read;
        }

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            // Names only: Enum.TryParse would also take "7", which is not a name this build wrote.
            if (reader.TokenType == JsonTokenType.String && reader.GetString() is { Length: > 0 } wire && char.IsAsciiLetter(wire[0])
                && Enum.TryParse<TPart>(wire, ignoreCase: true, out var part) && Enum.IsDefined(part))
            {
                read.Add(part);
                continue;
            }

            reader.Skip();
            read.Add(WidgetStyles.FromInt<TPart>(StyleJson.Unknown));
        }

        return read;
    }

    public override void Write(Utf8JsonWriter writer, List<TPart> value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStartArray();
        foreach (var part in value ?? [])
        {
            writer.WriteStringValue(WidgetStyles.WireName(part));
        }

        writer.WriteEndArray();
    }
}
