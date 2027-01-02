namespace Themia.Core.Settings;

/// <summary>[S-24848] What a colour setting colours: a colour's row offers those already set for the same use first, then those of the others.</summary>
public enum ColourUse
{
    Accent,
    Card,
    Border,
    Item,
    ItemText,

    /// <summary>A view's mark.</summary>
    View,

    /// <summary>A picture's outline.</summary>
    Outline,

    /// <summary>A pen's ink.</summary>
    Pen,

    /// <summary>[S-24915] A part a widget draws (a graph, a level), changed for that widget alone.</summary>
    Part,
    Calendar,

    /// <summary>[S-25015] The tone of the file icons.</summary>
    IconTint,

    /// <summary>[S-25026] A title bar's title.</summary>
    Title,
}

/// <summary>[S-24848] A config with colours of its own, beside those every widget has.</summary>
public interface IColoured
{
    /// <summary>The colours somebody set (<c>#RRGGBB</c>), none that is a setting's default.</summary>
    IEnumerable<(ColourUse Use, string Hex)> SetColours();
}
