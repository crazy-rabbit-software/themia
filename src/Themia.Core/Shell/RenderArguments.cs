using System.Globalization;
using System.Text.RegularExpressions;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Shell;

/// <summary>
/// [S-1917] What follows <c>--render widget</c>, judged before anything is drawn: an option the render does not have, a word that
/// stands nowhere, a size or a look that cannot be read is refused by name with what there is, never left out of the picture.
/// Also the files a render leaves, which a refused or failed one takes away. The names come from the command's own usage.
/// </summary>
public static partial class RenderArguments
{
    /// <summary>The preview state that is every kind's: its plain face on the sample data, whether or not it lists the name.</summary>
    public const string PlainState = "sample";

    /// <summary>The longest side a render draws.</summary>
    public const double LongestSide = 2000;

    /// <summary>What a set of sizes may name beside a box.</summary>
    public static IReadOnlyList<string> SizeWords { get; } = ["range", "steps", "matrix", "wrap"];

    private static string SizesTaken => $"WxH from {WidgetSizing.Least} to {LongestSide}, or {string.Join(", ", SizeWords)}, separated by commas";

    /// <summary>
    /// What is wrong with <paramref name="args"/> (the kind, the picture, then the rest) as a command of <paramref name="usage"/>, or
    /// null: an option that is none of the usage's nor the <paramref name="process"/>'s, one without the value it takes, a word nothing reads.
    /// </summary>
    public static string? Refusal(IReadOnlyList<string> args, string usage, IReadOnlyList<string> process)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(process);
        var takes = UsageOption().Matches(usage).ToDictionary(m => m.Groups["name"].Value, m => m.Groups["value"].Value.Trim(), StringComparer.Ordinal);
        var at = 2;
        if (args.Count > 3 && IsNumber(args[2]) && IsNumber(args[3]))
        {
            if (Box(args[2], args[3]) is null)
            {
                return $"'{args[2]} {args[3]}' is not a size (w h, each from {WidgetSizing.Least} to {LongestSide})";
            }

            at = 4;
        }

        for (; at < args.Count; at++)
        {
            var arg = args[at];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                return $"'{arg}' belongs to no option (a value is one argument: quote it where it has a space)";
            }

            if (!takes.TryGetValue(arg, out var value))
            {
                if (process.Contains(arg, StringComparer.Ordinal))
                {
                    // The process's own (--lang de, --raster 100, --icon-census), read by the start.
                    at += at + 1 < args.Count && !args[at + 1].StartsWith("--", StringComparison.Ordinal) ? 1 : 0;
                    continue;
                }

                return $"no option {arg} (has: {string.Join(", ", takes.Keys.Concat(process).Distinct(StringComparer.Ordinal))})";
            }

            if (value.Length > 0)
            {
                if (at + 1 >= args.Count || takes.ContainsKey(args[at + 1]))
                {
                    return $"{arg} has no value (takes {value})";
                }

                at++;
            }
        }

        return null;
    }

    /// <summary>What is wrong with a <c>--sizes</c> list, naming the item, or null.</summary>
    public static string? SizesRefusal(string? list)
    {
        if (list is null)
        {
            return null;
        }

        var items = list.Split(',', StringSplitOptions.TrimEntries);
        return items.Where(i => !SizeWords.Contains(i, StringComparer.OrdinalIgnoreCase) && Box(i) is null)
            .Select(i => $"--sizes cannot take '{i}' (takes {SizesTaken})").FirstOrDefault();
    }

    /// <summary>What is wrong with a <c>--design</c> text, naming the pair and what its key takes (or the keys there are), or null.</summary>
    public static string? DesignRefusal(string? text)
        => DesignText.Apply(new DesignState(), text) is [var pair, ..]
            ? $"--design cannot take '{pair}' ({(DesignText.Takes(pair.Split('=')[0].Trim()) is { } takes ? "takes " + takes : $"takes key=value, the keys: {string.Join(", ", DesignText.Keys)}")})"
            : null;

    /// <summary>A box written <c>WxH</c>, or null where it is none a render draws.</summary>
    public static SizeDip? Box(string item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var parts = item.Split('x');
        return parts.Length == 2 ? Box(parts[0], parts[1]) : null;
    }

    /// <summary>A box of two written sides, or null where it is none a render draws.</summary>
    public static SizeDip? Box(string width, string height)
        => Side(width) is { } w && Side(height) is { } h ? new SizeDip(w, h) : null;

    /// <summary>
    /// The files the render of <paramref name="args"/> leaves, as they stand on the disk: its picture, the popups and the tree beside it, its
    /// layout. Only a <c>.png</c> and a <c>.json</c>: a command line in the wrong order never names another file for removal.
    /// </summary>
    public static IReadOnlyList<string> Files(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var files = new List<string>();
        try
        {
            if (args.Count > 1 && args[1].EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                var png = Path.GetFullPath(args[1]);
                files.Add(png);
                files.Add(png + ".tree.json");
                var stem = Path.GetFileNameWithoutExtension(png) + "-popup";
                if (Path.GetDirectoryName(png) is { } folder && Directory.Exists(folder))
                {
                    files.AddRange(Directory.EnumerateFiles(folder, "*.png").Where(f => Path.GetFileNameWithoutExtension(f) is var name
                        && name.StartsWith(stem, StringComparison.OrdinalIgnoreCase) && name.Length > stem.Length && name[stem.Length..].All(char.IsAsciiDigit)));
                }
            }

            if (RenderCommandLine.Option(args, "--layout-json") is { } layout && layout.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                files.Add(Path.GetFullPath(layout));
            }
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            // ignore: a path that is none leaves no file; the render itself says so
        }

        return [.. files.Where(File.Exists)];
    }

    /// <summary>Remove <see cref="Files"/>, so a picture that is there is this render's; the files that could not be removed, each with why.</summary>
    public static IReadOnlyList<string> Clear(IReadOnlyList<string> args)
    {
        var kept = new List<string>();
        foreach (var file in Files(args))
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                kept.Add($"{file}: {ex.Message}");
            }
        }

        return kept;
    }

    private static bool IsNumber(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _);

    private static double? Side(string text)
        => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var side) && side >= WidgetSizing.Least && side <= LongestSide ? side : null;

    [GeneratedRegex(@"\[(?<name>--[a-z][a-z-]*)(?<value> [^\]]+)?\]")]
    private static partial Regex UsageOption();
}
