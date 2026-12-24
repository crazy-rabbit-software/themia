using Themia.Core.Localization;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-3652] What an event of the agenda's list, and of a search's, offers. Pure.</summary>
public static class AgendaSpec
{
    /// <summary>The action id the view carries out: it opens the event where it lives.</summary>
    public const string OpenId = "open";

    /// <summary>The action id of joining an event's meeting.</summary>
    public const string JoinId = "join";

    /// <summary>
    /// [S-3652] An event's actions: it opens (a click or Enter) through the view, which knows where it lives ([S-1268]: Outlook for Windows or the
    /// provider's page), and its meeting is joined; one with nowhere to open (CalDAV) and a birthday do not open.
    /// </summary>
    public static IReadOnlyList<KitAction> Actions(bool openable, bool joins = false)
    {
        var actions = new List<KitAction>();
        if (openable)
        {
            actions.Add(new KitAction(KitActionKind.Open, Str.CtxMenu_Open.Text(), Id: OpenId));
        }

        if (joins)
        {
            actions.Add(new KitAction(KitActionKind.Change, Str.Schedule_Join.Text(), KitIcon.App, Id: JoinId));
        }

        return actions;
    }
}
