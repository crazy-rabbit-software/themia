using System.Globalization;
using System.Text.Json;
using Themia.Core.Diagnostics;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-24329] What LibreHardwareMonitor's own web server (its menu's Options › Remote web server › Run) says of the processor's
/// temperature, parsed. The whole list of sensors is asked for once, to find the processor's; from then on that one sensor
/// alone, an answer of a few dozen bytes. Its <c>value</c> is always in °C, whatever unit and language the program shows.
/// <para>
/// [S-24832] OpenHardwareMonitor, which LibreHardwareMonitor came from, has the same server on the same port, but its list names no sensor by an
/// id and offers none alone: its temperature is read from the list itself (<see cref="Named"/>).
/// </para>
/// Pure: the host does the asking.
/// </summary>
public static class CpuSensorWeb
{
    /// <summary>The port both programs offer their readings on unless the user changed it.</summary>
    public const int Port = 8085;

    /// <summary>With nobody answering, the next try is this much later: a program that is not there is not asked on every tick.</summary>
    public static readonly TimeSpan Retry = TimeSpan.FromSeconds(30);

    /// <summary>[S-24832] A program whose whole list is read each time is asked no more often.</summary>
    public static readonly TimeSpan Whole = TimeSpan.FromSeconds(5);

    /// <summary>
    /// A reading older than this is no reading: the program stopped answering. [S-24830] An answer is shown at the read after the one that asked
    /// for it, so it may be as old as the time between two.
    /// </summary>
    public static TimeSpan Fresh(TimeSpan between) => between + TimeSpan.FromSeconds(9);

    private const int MaxDepth = 32;

    /// <summary>
    /// The names LibreHardwareMonitor gives the processor's own temperature, best first: Intel's package; AMD's control
    /// temperature by generation; the hottest core as a last resort.
    /// </summary>
    private static readonly string[] Labels = ["CPU Package", "Core (Tctl/Tdie)", "Core (Tdie)", "Core (Tctl)", "CPU Cores", "Core Max"];

    /// <summary>Every sensor of this PC, as a tree.</summary>
    public static Uri All { get; } = new($"http://127.0.0.1:{Port}/data.json");

    /// <summary>One sensor's reading.</summary>
    public static Uri Of(string sensor) => new($"http://127.0.0.1:{Port}/Sensor?action=Get&id={Uri.EscapeDataString(sensor)}");

    /// <summary>The id of the processor's temperature in the tree, or null when it holds none or is not such a tree.</summary>
    public static string? Find(string json)
    {
        if (Parse(json) is not { } document)
        {
            return null;
        }

        using (document)
        {
            var best = (Rank: int.MaxValue, Id: (string?)null);
            Search(document.RootElement, ref best);
            return best.Id;
        }
    }

    /// <summary>
    /// [S-24832] The processor's temperature in OpenHardwareMonitor's list, in °C: under a processor (its picture is <c>cpu.png</c>) the package,
    /// else AMD's control temperature, else the hottest of its cores. Null when the list has none, or is LibreHardwareMonitor's, whose sensors have ids.
    /// </summary>
    public static double? Named(string json)
    {
        if (Parse(json) is not { } document)
        {
            return null;
        }

        using (document)
        {
            var found = new List<(string Name, double Celsius)>();
            Listed(document.RootElement, false, false, found);
            return found.Where(s => s.Name == "CPU Package").Select(s => (double?)s.Celsius).Max()
                ?? found.Where(s => s.Name == "CPU Tctl").Select(s => (double?)s.Celsius).Max()
                ?? found.Select(s => (double?)s.Celsius).Max();
        }
    }

    /// <param name="processor">Whether the node is a processor's.</param>
    /// <param name="heat">Whether it is among its temperatures.</param>
    private static void Listed(JsonElement node, bool processor, bool heat, List<(string Name, double Celsius)> found)
    {
        if (node.ValueKind != JsonValueKind.Object || Text(node, "SensorId") is not null)
        {
            return;
        }

        var picture = Text(node, "ImageURL") ?? string.Empty;
        processor |= picture.EndsWith("/cpu.png", StringComparison.Ordinal);
        if (processor && heat && Text(node, "Text") is { } name && Written(Text(node, "Value")) is { } celsius)
        {
            found.Add((name, celsius));
        }

        if (node.TryGetProperty("Children", out var children) && children.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in children.EnumerateArray())
            {
                Listed(child, processor, picture.EndsWith("/temperature.png", StringComparison.Ordinal), found);
            }
        }
    }

    /// <summary>"45.0 °C", "45,0 °C" or "113.0 °F" as the program's language and unit write it, in °C; null for "-" and for what no processor has.</summary>
    private static double? Written(string? value)
    {
        var parts = (value ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || !double.TryParse(parts[0].Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var read))
        {
            return null;
        }

        var celsius = parts[1].EndsWith('F') ? (read - 32) / 1.8 : parts[1].EndsWith('C') ? read : double.NaN;
        return celsius is >= CpuDetailRules.MinCelsius and <= CpuDetailRules.MaxCelsius ? celsius : null;
    }

    /// <summary>The temperature in one sensor's answer, in °C; null when the sensor is gone, empty or absurd.</summary>
    public static double? Celsius(string json)
    {
        if (Parse(json) is not { } document)
        {
            return null;
        }

        using (document)
        {
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("value", out var value)
                && value.ValueKind == JsonValueKind.Number
                && value.TryGetDouble(out var celsius)
                && celsius is >= CpuDetailRules.MinCelsius and <= CpuDetailRules.MaxCelsius
                    ? celsius
                    : null;
        }
    }

    private static void Search(JsonElement node, ref (int Rank, string? Id) best)
    {
        if (node.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        if (Text(node, "Type") == "Temperature"
            && Text(node, "SensorId") is { } id
            && (id.StartsWith("/intelcpu/", StringComparison.Ordinal) || id.StartsWith("/amdcpu/", StringComparison.Ordinal))
            && Array.IndexOf(Labels, Text(node, "Text")) is >= 0 and var rank
            && rank < best.Rank)
        {
            best = (rank, id);
        }

        if (node.TryGetProperty("Children", out var children) && children.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in children.EnumerateArray())
            {
                Search(child, ref best);
            }
        }
    }

    private static string? Text(JsonElement node, string name)
        => node.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>Null for what is no JSON: another program may hold the port.</summary>
    private static JsonDocument? Parse(string json)
    {
        try
        {
            return JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = MaxDepth });
        }
        catch (JsonException ex)
        {
            Log.Debug("cpu", $"port {Port} did not answer as LibreHardwareMonitor: {ex.Message}");
            return null;
        }
    }
}
