using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.Readings;

namespace Themia.Widget.NetworkAdapters;

/// <summary>[S-22175] What the adapters' list says in a card too small for its title bar and items ([S-22110]). Pure.</summary>
public static class AdapterFace
{
    /// <summary>The first adapter's reading: its name and its download now; "Idle" while nothing moves over it. No word under it: an upload would come and go with the traffic.</summary>
    /// <param name="adapters">The adapters shown, in the list's order; at least one.</param>
    /// <param name="style">The arrangement they stand in.</param>
    public static ListFace Of(Locale locale, IReadOnlyList<InterfaceRate> adapters, ItemStyle style)
    {
        ArgumentNullException.ThrowIfNull(adapters);
        var first = adapters[0];
        var rate = MeterWords.RateFigure(locale, first.Down);
        return new ListFace
        {
            Glyph = Glyphs.Network,
            Row = ItemLayout.RowNatural(ItemLayout.ValueDensity(style)),
            Others = [.. adapters.Skip(1).Select(a => a.Name)],
            Reading = AdapterRows.Idle(first)
                ? new ListReading(first.Name, NetworkAdaptersStr.NetworkAdapters_Row_Idle.Text(locale), LocaleFormat.Integer(locale, 0), ColourRole.TextSecondary) { Hold = MeterWords.RateHeld(locale) }
                : new ListReading(first.Name, rate.Value + rate.Unit, rate.Least ?? rate.Value) { Hold = MeterWords.RateHeld(locale) },
        };
    }
}
