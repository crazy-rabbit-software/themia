using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Scenes;

/// <summary>[S-22971] A prefilled view as a scene, for <c>--render view</c>: its widgets where a display of <c>screen</c> lays them, over a taskbar.</summary>
public static class ViewTemplateScene
{
    /// <summary>The scene of <paramref name="template"/> on a <paramref name="screen"/> in DIPs, its foot Windows' taskbar.</summary>
    public static SceneFile Of(ViewTemplate template, SceneScreen screen, AppTheme theme)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(screen);
        var on = ScaleScreen.Of(new ScreenMetrics(screen.Width, screen.Height) { Allowed = new FracRect(0, 0, 1, (screen.Height - Taskbar) / screen.Height) });
        var widgets = ViewTemplates.Laid(template, on).Select((one, i) => new SceneWidget(
            $"$.view.{template.Id}.widgets[{i}]",
            $"{one.Widget.Kind}-{i}".Replace(WidgetPick.Separator, '-'),
            new WidgetId(WidgetPick.Split(one.Widget.Kind).Kind),
            new SceneRect(one.Box.X * GridGeometry.CellDip, one.Box.Y * GridGeometry.CellDip, one.Box.W * GridGeometry.CellDip, one.Box.H * GridGeometry.CellDip),
            Bare: one.Widget.Bare,
            Config: one.Widget.Config,
            Preset: WidgetPick.Split(one.Widget.Kind).Preset)).ToList();
        return new SceneFile(screen, [new Scene(template.Id, theme, string.Empty, ReadyMadeScene.Wallpaper, widgets, null, Scale: 1, Taskbar: true)]);
    }

    /// <summary>Windows' taskbar, in DIPs.</summary>
    private const double Taskbar = 48;
}
