namespace Themia.Core.Model;

public sealed partial class ViewState
{
    /// <summary>
    /// [S-44] Bring a read view back inside its invariants, saying what changed: a name, an icon that is one glyph, a
    /// colour that is one, and its widgets: each with a config and an id of its own in the view, each repaired by its
    /// own rules (<see cref="WidgetInstance.RepairLook"/>, its boxes <see cref="WidgetInstance.RepairBox"/>). Its id, unique among the views, is the walk's
    /// (<see cref="Storage.StateRepair"/>).
    /// </summary>
    public IReadOnlyList<string> Repair()
    {
        // [S-19600] What the read had to mend binding the file's layouts to its widgets, first.
        var repairs = new List<string>(_readProblems ?? []);
        _readProblems = null;

        if (string.IsNullOrWhiteSpace(Name))
        {
            Name = "View";
            repairs.Add("view had no name");
        }

        if (Icon is not null && !IsGlyph(Icon))
        {
            // [S-703] Fall back to initials rather than draw whatever text got onto disk.
            Icon = null;
            repairs.Add($"view '{Id}' had an icon that is not a single glyph");
        }

        // [S-3811] A colour that does not parse draws the icon in the theme's colour, loudly.
        if (ViewOps.CleanColor(Color) is var color && color != Color)
        {
            if (color is null && !string.IsNullOrWhiteSpace(Color))
            {
                repairs.Add($"view '{Id}' had a colour that is not #RRGGBB; it uses the theme's");
            }

            Color = color;
        }

        // [S-19300] A made-on screen that is no size is not set yet: the next display that shows the view sets it.
        foreach (var layout in _layouts)
        {
            if (layout.MadeOn is { } made && !Geometry.ViewScreens.IsSize(made))
            {
                layout.MadeOn = null;
                repairs.Add($"view '{Id}' had a made-on screen that is no size ({made.Width} x {made.Height}); the display that shows it next sets it");
            }
            else if (layout.MadeOn is { } size && new Geometry.ScreenMetrics(size.Width, size.Height) is var whole
                && (whole.Width != size.Width || whole.Height != size.Height))
            {
                // [S-19621] A screen is whole cells of 10 DIPs: one made on 1536 x 864 laid out on 1530 x 860.
                layout.MadeOn = new Themia.Sdk.SizeDip(whole.Width, whole.Height);
                repairs.Add($"view '{Id}' had a made-on screen of no whole cells ({size.Width} x {size.Height}); it is {whole.Width} x {whole.Height}");
            }
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = _widgets.Count - 1; i >= 0; i--)
        {
            var widget = _widgets[i];

            // [S-6908] A widget is its config: one without a config is no widget this build knows.
            // The read never makes one (the store drops it before the typed read); this is for a
            // state built in memory.
            if (widget.Config is null)
            {
                RemoveAll(w => ReferenceEquals(w, widget));
                repairs.Add($"dropped widget '{widget.Id}' without a config from view '{Name}'");
                continue;
            }

            if (string.IsNullOrWhiteSpace(widget.Id) || !seen.Add(widget.Id))
            {
                widget.Id = Guid.NewGuid().ToString("n");
                seen.Add(widget.Id);
                repairs.Add("widget had a missing or duplicate id");
            }

            // Its own look once, through its first layout's placement; then its box in every layout.
            var placements = _layouts.Select(l => l.Widgets.FirstOrDefault(p => ReferenceEquals(p.Widget, widget))).OfType<WidgetInstance>().ToList();
            repairs.AddRange((placements.FirstOrDefault() ?? new WidgetInstance(widget)).RepairLook());
            foreach (var placement in placements.Where(p => _unboxed?.Contains(p) != true))
            {
                repairs.AddRange(placement.RepairBox());
            }
        }

        LayUnboxed();
        return repairs;
    }

    /// <summary>One visible glyph: a single UTF-16 unit, or one surrogate pair.</summary>
    private static bool IsGlyph(string text)
        => text.Length == 1 ? !char.IsWhiteSpace(text[0]) && !char.IsControl(text[0])
            : text.Length == 2 && char.IsSurrogatePair(text[0], text[1]);
}
