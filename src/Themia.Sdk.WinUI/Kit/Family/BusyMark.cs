using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Shell.Motion;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-6710] [S-24266] Something is being fetched: Windows' ring, turning; with animations off three dots that stand still. The one busy
/// mark of the app, so no ring turns where nothing is to move.
/// </summary>
public sealed partial class BusyMark : Grid
{
    private readonly ProgressRing _ring = new() { Width = FamilyShape.Icon, Height = FamilyShape.Icon, IsActive = false };

    private FontIcon? _still;

    public BusyMark(bool active = true)
    {
        Width = Height = FamilyShape.Icon;
        VerticalAlignment = VerticalAlignment.Center;
        Children.Add(_ring);
        IsActive = active;
    }

    /// <summary>Whether it is out; asked anew whether it may turn each time it goes out.</summary>
    public bool IsActive
    {
        get;
        set
        {
            field = value;
            var turns = SystemMotion.AnimationsEnabled;
            _ring.IsActive = value && turns;
            if (value && !turns && _still is null)
            {
                Children.Add(_still = Family.Glyph(Glyphs.More, FamilyShape.Icon, ColourRole.TextSecondary));
            }

            if (_still is not null)
            {
                _still.Visibility = value && !turns ? Visibility.Visible : Visibility.Collapsed;
            }
        }
    }
}
