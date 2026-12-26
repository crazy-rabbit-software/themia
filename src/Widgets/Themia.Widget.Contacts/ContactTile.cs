using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Contacts;

namespace Themia.App.Widgets;

/// <summary>
/// [S-23672] A way to reach the Contact as a tile: a standard button as large as the layout gives it, its icon before its words or over them. Made
/// once and written again, so a refresh makes none.
/// </summary>
internal sealed class ContactTile
{
    private readonly StackPanel _face = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly FontIcon _icon = new() { FontSize = FamilyShape.Icon, Width = FamilyShape.Icon, Height = FamilyShape.Icon };
    private readonly TextBlock _words = new() { TextWrapping = TextWrapping.NoWrap };
    private ContactWay? _way;

    public ContactTile(Action<ContactWay> press)
    {
        // The words name no brush: they take the button's, as it is pressed.
        _face.Children.Add(_icon);
        _face.Children.Add(_words);
        Root.Content = _face;
        Root.Click += (_, _) =>
        {
            if (_way is { } way)
            {
                press(way);
            }
        };

        // A tile's own click is never the card's.
        Root.Tapped += static (_, args) => args.Handled = true;
    }

    public Button Root { get; } = new() { AllowFocusOnInteraction = false, IsTabStop = false, VerticalContentAlignment = VerticalAlignment.Center };

    public void Show(ContactSpot spot)
    {
        _way = spot.Way!;
        (Root.Width, Root.Height) = (spot.Box.Width, spot.Box.Height);
        Root.CornerRadius = new CornerRadius(TimeFrameLayout.AnswerCorner(spot.Box.Height));
        Root.Padding = new Thickness(spot.Pad, 0, 0, 0);
        Root.HorizontalContentAlignment = _face.HorizontalAlignment = spot.Middle ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _face.Orientation = spot.Middle ? Orientation.Vertical : Orientation.Horizontal;
        _face.Spacing = spot.Middle ? FamilySpace.S1 : FamilySpace.S3;
        _icon.Glyph = spot.Glyph;
        _words.Visibility = spot.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        _words.Text = spot.Text;
        _words.TextAlignment = spot.Middle ? TextAlignment.Center : TextAlignment.Left;
        Family.Step(_words, spot.Step);

        // One that can neither be called nor written to is said, not pressed.
        Root.IsHitTestVisible = _way.Works;
        var name = $"{(_way.Kind == ContactLinkKind.Call ? Str.CtxMenu_Call : Str.CtxMenu_SendEmail).Text()}: {_way.Value}";
        if (AutomationProperties.GetName(Root) != name)
        {
            ToolTipService.SetToolTip(Root, name);
            AutomationProperties.SetName(Root, name);
        }
    }
}
