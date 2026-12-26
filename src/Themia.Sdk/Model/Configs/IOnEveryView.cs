namespace Themia.Core.Model;

/// <summary>
/// [S-24620] The config of a widget that can stand on every view at once, as one widget: the host keeps one on each view, in one
/// place, with one look and one set of settings (<c>EveryView</c>). A kind that can only offers the switch.
/// </summary>
public interface IOnEveryView
{
    /// <summary>Whether it stands on every view, or on the one it was put on alone.</summary>
    bool EveryView { get; set; }

    /// <summary>What the views' own ones share, the host's to give; null while it stands on one view, or is new.</summary>
    string? EveryViewId { get; set; }
}
