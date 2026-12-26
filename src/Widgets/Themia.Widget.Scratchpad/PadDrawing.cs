using System.Text.Json;
using System.Text.Json.Serialization;
using Themia.Core.Diagnostics;
using Themia.Core.Model;

namespace Themia.Widget.Scratchpad;

/// <summary>
/// [S-24565] A drawing, kept as strokes rather than as a picture: they are redrawn at whatever size the pad now is and stay crisp, they can be undone and
/// erased one by one, and the file is small.
/// <para>
/// The <i>path</i> is normalised to the unit square of the pad it was drawn on, whose proportions
/// and width are kept beside it (<see cref="Shape"/>, <see cref="Across"/>), so it is shown as large as it was made, smaller where
/// the card is too small for it and never stretched; the pen <i>width</i> is in pixels.
/// </para>
/// </summary>
public sealed class PadDrawing
{
    /// <summary>The drawing, oldest stroke first. Drawing order is paint order.</summary>
    public List<InkStroke> Strokes { get; set; } = [];

    /// <summary>[S-21713] The width over the height of the pad the drawing's unit square is; 0: a new pad's.</summary>
    public double Shape { get; set; }

    /// <summary>[S-21713] How wide that pad was, in DIPs, so the drawing is never shown larger than it was made; 0: not kept (<see cref="PadFrame.Made"/>).</summary>
    public double Across { get; set; }

    /// <summary>The drawing as its file holds it.</summary>
    public string Write() => JsonSerializer.Serialize(this, PadJsonContext.Default.PadDrawing);

    /// <summary>
    /// A drawing's file read: an empty one is an empty drawing, one that is none is null and is never written over. What is no stroke in it is left out.
    /// </summary>
    public static PadDrawing? Read(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new PadDrawing();
        }

        try
        {
            if (JsonSerializer.Deserialize(text, PadJsonContext.Default.PadDrawing) is not { } read)
            {
                return null;
            }

            read.Strokes = [.. (read.Strokes ?? []).Where(static stroke => stroke is not null)];
            foreach (var stroke in read.Strokes)
            {
                stroke.Color ??= string.Empty;
                stroke.Points ??= [];
            }

            return read;
        }
        catch (JsonException ex)
        {
            Log.Error("scratchpad", "a drawing's file is damaged; it is left as it is", ex);
            return null;
        }
    }
}

/// <summary>A drawing's file: written on every stroke, so without the line breaks a person would read it by.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PadDrawing))]
internal sealed partial class PadJsonContext : JsonSerializerContext;
