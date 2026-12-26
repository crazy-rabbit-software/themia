using Themia.Core.Widgets;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-24060] What can be done with the live thing a desktop icon stands for, as the desktop's menu and its opening ask the icon itself: only
/// it knows its thing now, so the host names no kind of thing. UI thread only.
/// </summary>
public interface IDeskThingActs
{
    /// <summary>The menu's lines of the thing itself, between Open and Properties, as it is now; empty for none.</summary>
    IReadOnlyList<FileCommand> Commands { get; }

    /// <summary>Carry out one of <see cref="Commands"/>.</summary>
    void Run(FileCommand command);

    /// <summary>
    /// [S-24070] What opening it carries out now, for the menu's first line ("Turn off", "Shut down"); null where it opens a place, or can
    /// carry out nothing now.
    /// </summary>
    (string Glyph, string Text)? Act { get; }

    /// <summary>[S-24085] Whether opening it would open nothing now (no song is playing): the menu's Open is greyed.</summary>
    bool OpensNothing { get; }

    /// <summary>
    /// The icon alone was opened: carry it out here (join the network, turn the switch over) and say so, or false where opening it opens its
    /// place. Never asked of one icon of several ([S-24061]).
    /// </summary>
    bool Open();
}
