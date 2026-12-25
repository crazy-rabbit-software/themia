using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Services;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Widgets;

/// <summary>
/// [S-22691] The colours a screen-time graph draws its apps in, from their icons (<see cref="AppColours"/>): the icon the widgets show anyway is asked for once
/// an app and its colour kept, for every widget. An app whose icon is still being read has none; the view draws again when it is there. UI thread.
/// </summary>
/// <param name="themed">The view, whose theme the colours are for.</param>
/// <param name="changed">Draws the view again: a colour was read, or the theme changed.</param>
public sealed class ScreenTimeColours
{
    private const string Scope = "app-colours";

    /// <summary>[S-6600] The most colours kept; past it they are read again.</summary>
    private const int Cap = 512;

    /// <summary>The apps a graph tells apart, the busiest: the others have no part of their own in any.</summary>
    private const int Most = 24;

    private static readonly Dictionary<(string Path, LogoTheme Theme), string> Known = [];

    private readonly FrameworkElement _themed;
    private readonly Action _changed;
    private bool _reading;

    public ScreenTimeColours(FrameworkElement themed, Action changed)
    {
        ArgumentNullException.ThrowIfNull(themed);
        (_themed, _changed) = (themed, changed);
        themed.ActualThemeChanged += (_, _) => changed();
    }

    /// <summary>Each app's colour by its key, <paramref name="apps"/> busiest first.</summary>
    public IReadOnlyDictionary<string, string> Of(IReadOnlyList<ScreenTimeApp> apps, IScreenTimeSource? source)
    {
        ArgumentNullException.ThrowIfNull(apps);
        var theme = AppIconSource.ThemeOf(_themed);
        List<(string App, string Colour)> read = [];
        List<string> missing = [];
        foreach (var app in apps.Take(Most))
        {
            if (source?.ColourOf(app.App) is { } given)
            {
                read.Add((app.App, given));
            }
            else if (app.Path is not { Length: > 0 } path)
            {
                read.Add((app.App, AppColours.Plain));
            }
            else if (Known.TryGetValue((path, theme), out var known))
            {
                read.Add((app.App, known));
            }
            else
            {
                missing.Add(path);
            }
        }

        if (missing.Count > 0 && !_reading)
        {
            _ = ReadAsync(missing, theme);
        }

        var drawn = AppColours.Of([.. read.Select(r => r.Colour)], theme == LogoTheme.Light);
        return read.Zip(drawn).ToDictionary(pair => pair.First.App, pair => pair.Second, StringComparer.Ordinal);
    }

    private async Task ReadAsync(IReadOnlyList<string> paths, LogoTheme theme)
    {
        _reading = true;
        try
        {
            await Task.WhenAll(paths.Select(path => ReadAsync(path, theme))).ConfigureAwait(true);
        }
        finally
        {
            _reading = false;
        }

        _changed();
    }

    private static async Task ReadAsync(string path, LogoTheme theme)
    {
        var colour = AppColours.Plain;
        try
        {
            if (await AppIconSource.GetAsync(path, theme).ConfigureAwait(true) is WriteableBitmap icon)
            {
                colour = AppColours.OfIcon(icon.PixelBuffer.ToArray());
            }
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, $"could not read the colour of the icon of {path}", ex);
        }

        if (Known.Count >= Cap)
        {
            Known.Clear();
        }

        Known[(path, theme)] = colour;
    }
}
