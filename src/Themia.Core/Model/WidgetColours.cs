using System.Text.Json;
using System.Text.Json.Serialization;
using Themia.Core.Diagnostics;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>
/// [S-24916] The colours a widget was given of its own, by slot (<see cref="ColourSlot"/>): only those the user set, every other slot
/// follows the theme and the accent. Part of the widget's own look, so a copy, a layout, an undo and a backup carry them. Stored as
/// <c>{ "accent": { "light": "#C42B1C", "dark": "#FF99A4" } }</c>. Immutable.
/// </summary>
[JsonConverter(typeof(WidgetColoursJson))]
public sealed class WidgetColours
{
    /// <summary>None set: the widget as it comes.</summary>
    public static WidgetColours None { get; } = new([]);

    private readonly SortedDictionary<ColourRole, ColourPair> _set;

    private WidgetColours(SortedDictionary<ColourRole, ColourPair> set) => _set = set;

    /// <summary>Whether any slot has a colour of its own.</summary>
    public bool IsSet => _set.Count > 0;

    /// <summary>The slots set, each with its colours.</summary>
    public IEnumerable<(ColourRole Role, ColourPair Colours)> Set => _set.Select(s => (s.Key, s.Value));

    /// <summary>A slot's own colours; none where it follows the theme.</summary>
    public ColourPair Of(ColourRole role) => _set.GetValueOrDefault(role, ColourPair.None);

    /// <summary>These with <paramref name="role"/> in <paramref name="colours"/>, or following the theme again (none). A role that is no slot changes nothing.</summary>
    public WidgetColours With(ColourRole role, ColourPair colours)
    {
        ArgumentNullException.ThrowIfNull(colours);
        if (!ColourSlots.Roles.Contains(role))
        {
            return this;
        }

        var set = new SortedDictionary<ColourRole, ColourPair>(_set);
        if (colours.IsSet)
        {
            set[role] = colours;
        }
        else
        {
            set.Remove(role);
        }

        return set.Count == 0 ? None : new WidgetColours(set);
    }

    /// <summary>The same as far as anything drawn can tell.</summary>
    public bool SameAs(WidgetColours? other)
        => other is not null && _set.Count == other._set.Count && _set.All(s => s.Value.SameAs(other.Of(s.Key)));

    /// <summary>[S-24916] These inside their invariant, each side a colour or empty, and what was wrong for the load log. Missing ones are none, silently.</summary>
    public static (WidgetColours Colours, IReadOnlyList<string> Repairs) Repaired(WidgetColours? stored)
    {
        var held = None;
        var repairs = new List<string>();
        foreach (var (role, colours) in stored?.Set ?? [])
        {
            var (pair, repair) = ColourPair.Repaired(colours, $"{ColourSlots.Key(role)} colour");
            held = held.With(role, pair);
            if (repair is not null)
            {
                repairs.Add(repair);
            }
        }

        return (held, repairs);
    }
}

/// <summary>
/// [S-24916] The slots' colours in the state file, hand-written for Native AOT. A slot this build does not know, or one that is no pair of texts, is
/// left out and logged, never a reason to lose the widget; a text that is no colour is the load repair's (<see cref="WidgetColours.Repaired"/>).
/// </summary>
public sealed class WidgetColoursJson : JsonConverter<WidgetColours>
{
    private const string Scope = "design";

    public override WidgetColours Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            Log.Warn(Scope, "a widget's colours are no object; using the defaults");
            return WidgetColours.None;
        }

        var colours = WidgetColours.None;
        foreach (var slot in document.RootElement.EnumerateObject())
        {
            if (ColourSlots.Of(slot.Name) is not { } role)
            {
                Log.Warn(Scope, $"a widget has no colour '{slot.Name}'; left out");
            }
            else if (slot.Value.ValueKind != JsonValueKind.Object || !Side(slot.Value, "light", out var light) || !Side(slot.Value, "dark", out var dark))
            {
                Log.Warn(Scope, $"a widget's colour '{slot.Name}' is no pair of colours; using the default");
            }
            else
            {
                colours = colours.With(role, new ColourPair(light, dark));
            }
        }

        return colours;
    }

    public override void Write(Utf8JsonWriter writer, WidgetColours value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        writer.WriteStartObject();
        foreach (var (role, colours) in value.Set)
        {
            writer.WriteStartObject(ColourSlots.Key(role));
            writer.WriteString("light", colours.Light);
            writer.WriteString("dark", colours.Dark);
            writer.WriteEndObject();
        }

        writer.WriteEndObject();
    }

    /// <summary>A side that is not there is not set; one that is no text is wrong.</summary>
    private static bool Side(JsonElement pair, string name, out string? colour)
    {
        colour = null;
        if (!pair.TryGetProperty(name, out var side) || side.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (side.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        colour = side.GetString();
        return true;
    }
}
