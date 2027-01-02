using Themia.Core.Geometry;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>[S-24394] The display a new view is made on: its grid with the visible part, its widget scale, and how the desktop icons of the view the user is on are drawn, which the new one takes ([S-24430]).</summary>
public sealed record NewViewDesk(ScaleScreen On, double Scale, DesktopLook Look)
{
    /// <summary>What the view is called when no template names it.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>[S-25100] The icon grid of the view the user is on, which the new one takes.</summary>
    public Desktop.IconGrid Grid { get; init; }
}

/// <summary>
/// [S-24394] A new view, whole: a prefilled one's widgets (<see cref="ViewTemplates"/>) or none. [S-24955] No desktop icon: each has its
/// one place on the view it is on. Add-view mode shows the view made here and Add stores that very one, so what was previewed is what
/// is there. Pure.
/// </summary>
public static class NewViews
{
    /// <summary>The view of <paramref name="template"/> (null: an empty one) for <paramref name="desk"/>, every id new.</summary>
    public static ViewState Make(ViewTemplate? template, NewViewDesk desk)
    {
        ArgumentNullException.ThrowIfNull(desk);
        var view = template is null
            ? ViewState.Create(desk.Name, desk.On.Grid, desk.On.Area)
            : ViewTemplates.View(template, desk.On, ViewTemplates.Size(template, desk.On, desk.Scale));
        view.IconLaw = new Desktop.IconLaw(desk.Look, desk.Grid);
        return view;
    }
}
