using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Head;

/// <summary>[S-20160] What a head's values mean together, pure: the one place that says a widget stands rolled up.</summary>
public static class RollUps
{
    /// <summary>[S-20160] Whether <paramref name="config"/>'s widget stands in its head alone now: a head shown, the option on, rolled up, not open for now.</summary>
    public static bool IsUp(object? config) => config is IHeaded { Head: { } head } && IsUp(head);

    /// <inheritdoc cref="IsUp(object?)"/>
    public static bool IsUp(HeadConfig? head) => head is { Place: not HeadPlace.Hidden, RollUp: true, RolledUp: true, Peeking: false };

    /// <summary>[S-20161] Switch the option; off, a rolled-up widget stands open.</summary>
    public static void Allow(HeadConfig head, bool on)
    {
        ArgumentNullException.ThrowIfNull(head);
        head.RollUp = on;
        if (!on)
        {
            (head.RolledUp, head.Peeking) = (false, false);
        }
    }

    /// <summary>[S-20290] Move the head, or hide it: with no head to stand in, a rolled-up widget stands open. The option is kept.</summary>
    public static void Stand(HeadConfig head, HeadPlace place)
    {
        ArgumentNullException.ThrowIfNull(head);
        head.Place = place;
        if (place == HeadPlace.Hidden)
        {
            (head.RolledUp, head.Peeking) = (false, false);
        }
    }

    /// <summary>[S-20160] Roll the widget up or let it down; false where nothing changed or it does not roll up.</summary>
    public static bool Roll(HeadConfig head, bool up)
    {
        ArgumentNullException.ThrowIfNull(head);
        if ((head.RolledUp == up && !head.Peeking) || (up && !Rolls(head)))
        {
            return false;
        }

        (head.RolledUp, head.Peeking) = (up, false);
        return true;
    }

    /// <summary>[S-20161] Whether the widget rolls up at all: the option on and a head to click.</summary>
    public static bool Rolls(HeadConfig? head) => head is { RollUp: true, Place: not HeadPlace.Hidden };

    /// <summary>[S-20163] Open a rolled-up widget for now, or end that; false where nothing changed.</summary>
    public static bool Peek(HeadConfig head, bool open)
    {
        ArgumentNullException.ThrowIfNull(head);
        if (head.Peeking == open || (open && !IsUp(head)))
        {
            return false;
        }

        head.Peeking = open;
        return true;
    }

    /// <summary>[S-563] [S-20161] A hand-edited head made whole: a missing one a new list's, an unknown place Top, its title clean, and nothing rolled up that does not roll up.</summary>
    public static IEnumerable<string> Repair(IHeaded config, string kind)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Head is null)
        {
            config.Head = new HeadConfig();
            yield return $"{kind}: its title bar's settings were null; it has a new one's";
        }

        var head = config.Head;
        if (!Enum.IsDefined(head.Place))
        {
            head.Place = HeadPlace.Top;
            yield return $"{kind}: its title bar stood nowhere known; it stands at the top";
        }

        var title = HeadLayout.CleanTitle(head.Title, string.Empty);
        if (!string.Equals(title, head.Title, StringComparison.Ordinal))
        {
            head.Title = title;
            yield return $"{kind}: its title was not a kept title";
        }

        if (head.RolledUp && !Rolls(head))
        {
            head.RolledUp = false;
            yield return $"{kind}: rolled up with rolling up switched off or no title bar; it stands open";
        }
    }
}

/// <summary>
/// [S-20163] When a rolled-up widget stands open for now, as a state: its search is open, or the pointer is over it and it
/// opens on that; and once open it stays while something holds it (its rename box, a drag from it). Each step says what to
/// ask the host, or nothing. One card's own: another display's card of the same widget neither opens nor closes it.
/// </summary>
public sealed class HeadPeek
{
    /// <summary>Whether this card holds the widget open now.</summary>
    public bool Open { get; private set; }

    /// <summary>Whether the pointer is over the widget (its icons drawn over the card count).</summary>
    public bool Inside { get; set; }

    /// <summary>What to ask the host now: true to open the widget for now, false to end that, null for nothing.</summary>
    public bool? Step(bool rolledUp, bool hoverPeek, bool searching, bool held)
    {
        var open = rolledUp && (searching || (Inside && hoverPeek) || (Open && held));
        if (open == Open)
        {
            return null;
        }

        Open = open;
        return open;
    }

    /// <summary>The host ended it (rolled up again, let down for good, edit mode).</summary>
    public void Ended() => Open = false;
}

/// <summary>
/// [S-20165] The overview a rolled-up head shows at its end, before the chevron and the search icon (owner, 2026-12-22,
/// WR-142: "there should also be a little overview in the header that is shown"): a row of small icons, or a number led by
/// its glyph. In a narrow head the title is cut before the overview gives way; the icons go one by one, always whole.
/// </summary>
public static class HeadOverview
{
    /// <summary>A small icon's side.</summary>
    public const double Icon = FamilyShape.Icon;

    /// <summary>The gap between two icons, and between a number and its glyph.</summary>
    public const double Gap = FamilySpace.S1;

    /// <summary>How many icons stand while the title is cut for them; more only take the room the title leaves.</summary>
    public const int Kept = 3;

    /// <summary>The least of a title that is cut: under it the overview gives way.</summary>
    public const double LeastTitle = 48;

    /// <summary>The most icons a head is handed: more than any head's room is not loaded.</summary>
    public const int Most = 32;

    /// <summary>The width of <paramref name="count"/> icons side by side.</summary>
    public static double Width(int count) => count <= 0 ? 0 : (count * Icon) + ((count - 1) * Gap);

    /// <summary>
    /// How many of <paramref name="count"/> icons stand in <paramref name="room"/>, what the title (<paramref name="title"/>
    /// wide in full) and the overview share: as many whole ones as fit beside the whole title, at least
    /// <see cref="Kept"/> with the title cut for them, fewer where even its least does not fit.
    /// </summary>
    public static int Icons(double room, double title, int count)
    {
        var most = Math.Min(Math.Max(0, count), Most);
        var beside = Fit(room - title - HeadLayout.PartGap);
        return Math.Min(most, Math.Max(beside, Math.Min(Kept, Fit(room - Math.Min(title, LeastTitle) - HeadLayout.PartGap))));
    }

    /// <summary>Whether a number <paramref name="width"/> wide stands in <paramref name="room"/>, the title cut to its least for it.</summary>
    public static bool Fits(double room, double title, double width)
        => width <= room - Math.Min(title, LeastTitle) - HeadLayout.PartGap;

    private static int Fit(double width) => width < Icon ? 0 : (int)Math.Floor((width + Gap) / (Icon + Gap) + 1e-6);
}
