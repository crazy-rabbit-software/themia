using System.Text.Json;
using Themia.Core.Diagnostics;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-24329] What LibreHardwareMonitor's own web server (its menu's Options › Remote web server › Run) says of the processor's
/// temperature, parsed. The whole list of sensors is asked for once, to find the processor's; from then on that one sensor
/// alone, an answer of a few dozen bytes. Its <c>value</c> is always in °C, whatever unit and language the program shows.
/// Pure: the host does the asking.
/// </summary>
public static class CpuSensorWeb
{
    /// <summary>The port LibreHardwareMonitor offers its readings on unless the user changed it.</summary>
    public const int Port = 8085;

    /// <summary>With nobody answering, the next try is this much later: a program that is not there is not asked on every tick.</summary>
    public static readonly TimeSpan Retry = TimeSpan.FromSeconds(30);

    /// <summary>A reading older than this is no reading: the program stopped answering.</summary>
    public static readonly TimeSpan Fresh = TimeSpan.FromSeconds(10);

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
