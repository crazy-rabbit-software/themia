using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-16947] [S-16631] [S-4657] [S-15165] An item's lead in its slot (36 in a single item's row, 16 in its thin row, 32 in a column and a
/// card; a list's item at the side <see cref="ItemRows"/> lays it, <see cref="Fit"/>): a drive's own picture as This PC draws it (the system icon of its root, asked once
/// per drive and medium; its kind's stock icon where the drive is a render's or not there), a person's monogram in its
/// ring, a picture only the widget draws (an app's icon, through <see cref="Own"/>), else the glyph in its role. The glyph
/// stands until a picture is in.
/// </summary>
public sealed partial class ItemLeadSlot : Grid
{
    private readonly IWidgetHost _host;
    private readonly IconSlot _slot;
    private readonly FontIcon _glyph;
    private readonly bool _listed;
    private readonly TranslateTransform _ink = new();
    private double _side;
    private bool _cell, _stock;
    private ItemLead? _lead;
    private Border? _monogram;
    private FrameworkElement? _own;
    private string? _key;

    /// <param name="side">The slot's side.</param>
    /// <param name="glyph">The glyph's size in it.</param>
    /// <param name="listed">A list item's: its side is <see cref="Fit"/>'s, a glyph's ink starts on its left edge.</param>
    public ItemLeadSlot(IWidgetHost host, double side, double glyph, bool listed = false)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _side = side;
        _listed = listed;
        _slot = new IconSlot(side, tint: null);
        _glyph = Family.Glyph(string.Empty, glyph);
        _glyph.HorizontalAlignment = HorizontalAlignment.Center;
        _glyph.VerticalAlignment = VerticalAlignment.Center;
        _glyph.RenderTransform = _ink;
        Width = side;
        Height = side;
        Children.Add(_glyph);
        Children.Add(_slot);
        _slot.Visibility = Visibility.Collapsed;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// [S-21591] A list item's lead at <paramref name="side"/>: a picture and a disc fill it, a glyph is 16 (at 32 in a disc, as the
    /// initials' is), in a <paramref name="cell"/> of a Grid as large as the picture it stands for and without a disc. A picture made at
    /// another side is drawn at this one, and asked for again only over 16 (<see cref="ItemLeads.MadeAgain"/>).
    /// </summary>
    public void Fit(double side, bool cell)
    {
        if (side == _side && cell == _cell)
        {
            return;
        }

        var again = ItemLeads.MadeAgain(_side, side);
        _side = side;
        _cell = cell;
        Width = side;
        Height = side;
        _slot.Side = side;
        if (_monogram is not null)
        {
            _monogram.Width = side;
            _monogram.Height = side;
            _monogram.CornerRadius = Family.Round(side, side);
            Family.Step((TextBlock)_monogram.Child, Initials());
        }

        if (again && _lead is { } made)
        {
            DropOwn();
            Draw(made, _stock);
        }
        else if (_own is not null)
        {
            ScaleOf(_own);
        }

        if (_lead is { } lead)
        {
            Glyph(lead);
        }
    }

    /// <summary>The widget's picture drawn at the slot's side, whatever side it was made at.</summary>
    private void ScaleOf(FrameworkElement own)
    {
        var scale = own.Width > 0 ? _side / own.Width : 1;
        var (x, y) = (Math.Min(0, (_side - own.Width) / 2), Math.Min(0, (_side - own.Height) / 2));
        own.Margin = new Thickness(x, y, x, y);
        own.RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5);
        own.RenderTransform = scale == 1 ? null : new ScaleTransform { ScaleX = scale, ScaleY = scale };
    }

    /// <summary>A list item's glyph: its size, its disc and where its ink starts.</summary>
    private void Glyph(ItemLead lead)
    {
        if (!_listed)
        {
            return;
        }

        var size = _cell ? _side : FamilyShape.Icon;
        _glyph.FontSize = size;

        // Its box is its size's: at 32 in the box of a 16 it would be cut.
        (_glyph.Width, _glyph.Height) = (size, size);
        _disc = !_cell && _side > FamilyShape.Icon;
        _ink.X = !_cell && !_disc && lead.Glyph.Length > 0
            && InkMeter.Room(new InkText(lead.Glyph, Ink.FontOf(_glyph.FontFamily), size, _glyph.FontWeight.Weight, 0)) is { } room ? -Math.Max(0, room.Left) : 0;
        Disc();
    }

    private bool _disc;

    /// <summary>[S-21591] The disc of a picture that does not exist, filled as the initials' is; none under a picture that came.</summary>
    private void Disc()
    {
        var fill = _disc && _glyph.Visibility == Visibility.Visible;

        // Round only as a disc: a rounded grid clips what stands in it, a glyph's and a picture's sides with it.
        CornerRadius = fill ? Family.Round(_side, _side) : default;
        if (fill != _filled)
        {
            _filled = fill;
            Background = fill ? Family.Brush(ColourRole.Subtle) : null;
        }
    }

    private bool _filled;

    /// <summary>The step a person's initials stand on: a list's Caption, one step up in a Large cell's 48; a single item's grow with its circle ([S-19900]).</summary>
    private TypeStep Initials() => _listed
        ? _side >= FamilyShape.IconHuge ? FamilyType.BodyStrong : FamilyType.Caption
        : _side >= FamilyShape.IconHuge ? FamilyType.Title
        : _side >= FamilyShape.IconLarge ? FamilyType.BodyStrong
        : FamilyType.Caption;

    /// <summary>A picture only the widget draws for a lead with a key (an app's icon), at the slot's side; null: the glyph.</summary>
    public Func<ItemLead, double, FrameworkElement?>? Own { get; set; }

    /// <summary>[S-24309] The picture <see cref="Own"/> made for another lead shown as this one's, in place; false (or null): it is made anew.</summary>
    public Func<ItemLead, FrameworkElement, bool>? OwnAgain { get; set; }

    /// <summary>
    /// [S-16637] Whether it draws a picture (the ink of a face is its reading's then, as beside any picture); a glyph alone is
    /// measured as a glyph.
    /// </summary>
    public bool ShowsPicture => _key is not null;

    /// <summary>
    /// Show <paramref name="lead"/>; what is the same as before is not asked again. <paramref name="stock"/>: a drive other
    /// than this PC's system drive wears its kind's stock icon (a render's drives are not this PC's).
    /// </summary>
    public void Show(ItemLead lead, bool stock)
    {
        ArgumentNullException.ThrowIfNull(lead);
        Draw(lead, stock);
        (_lead, _stock) = (lead, stock);
        Glyph(lead);
    }

    private void Draw(ItemLead lead, bool stock)
    {
        _glyph.Glyph = lead.Glyph;
        _glyph.Foreground = Family.Brush(lead.Role);

        // [S-586] A monogram where it reads: a 16 slot holds no two initials, the glyph stands there.
        if (lead.Monogram is { Length: > 0 } initials && _side > FamilyShape.Icon)
        {
            ShowMonogram(initials);
            return;
        }

        HideMonogram();
        if (lead.Key is { Length: > 0 } key && Own is { } own)
        {
            ShowOwn($"own|{key}", lead, () => own(lead, _side));
            return;
        }

        // [S-16631] A drive that is not there and of no known kind has no picture (the shell gives none): its kind's glyph.
        if (lead.Drive is not { } drive || (drive.State == DriveState.Missing && DriveRules.StockIcon(drive) is null))
        {
            Plain();
            return;
        }

        // [S-15165] A render's drive that is not this PC's system drive wears its kind's stock icon (the shell's answer for a
        // letter this PC may not have changes from run to run); a drive that is not there too, as the shell gives none.
        var stocked = (stock && !string.Equals(drive.Root, SystemDrive.Root, StringComparison.OrdinalIgnoreCase)) || drive.State != DriveState.Ready;
        var stockIcon = stocked ? DriveRules.StockIcon(drive) : null;
        var driveKey = stocked ? $"{drive.Root}|{stockIcon}" : $"{drive.Root}|{drive.Label}|{drive.Total}";
        if (driveKey == _key)
        {
            return;
        }

        DropOwn();
        _key = driveKey;
        _slot.Reset(null);
        _slot.Visibility = Visibility.Visible;
        _glyph.Visibility = Visibility.Visible;
        const int system = 0x4;
        var pixels = (int)Math.Ceiling(_side * 4 * (XamlRoot?.RasterizationScale ?? 1));

        // An icon is decoration: the slot's load logs a failure and leaves the glyph standing.
        _ = LoadAsync(() => stockIcon is { } held
            ? _host.FileIcons.DriveIconAsync(held, pixels)
            : _host.FileIcons.IconAsync(new FolderEntry(drive.Letter, drive.Root, true, 0, default, false, system), pixels), driveKey);
    }

    /// <summary>The glyph alone.</summary>
    private void Plain()
    {
        DropOwn();
        if (_key is not null)
        {
            _key = null;
            _slot.Reset(null);
            _slot.Visibility = Visibility.Collapsed;
        }

        _glyph.Visibility = Visibility.Visible;
    }

    /// <summary>[S-586] A person's monogram: their initials in the secondary role on the subtle fill, round.</summary>
    private void ShowMonogram(string initials)
    {
        Plain();
        _glyph.Visibility = Visibility.Collapsed;
        if (_monogram is null)
        {
            var text = Family.Text(Initials(), ColourRole.TextSecondary);
            text.HorizontalAlignment = HorizontalAlignment.Center;
            text.VerticalAlignment = VerticalAlignment.Center;
            text.TextTrimming = TextTrimming.None;
            _monogram = new Border
            {
                Child = text,
                Width = _side,
                Height = _side,
                CornerRadius = Family.Round(_side, _side),
                Background = Family.Brush(ColourRole.Subtle),
            };
            Children.Add(_monogram);
        }

        ((TextBlock)_monogram.Child).Text = initials;
        _monogram.Visibility = Visibility.Visible;
    }

    private void HideMonogram()
    {
        if (_monogram is not null)
        {
            _monogram.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>The widget's own picture for the lead; the glyph under it until it draws.</summary>
    private void ShowOwn(string key, ItemLead lead, Func<FrameworkElement?> make)
    {
        if (key == _key && _own is not null)
        {
            return;
        }

        if (_own is { } standing && OwnAgain?.Invoke(lead, standing) == true)
        {
            _key = key;
            return;
        }

        DropOwn();
        _slot.Reset(null);
        _slot.Visibility = Visibility.Collapsed;
        _key = key;
        _glyph.Visibility = Visibility.Visible;
        if (make() is { } own)
        {
            own.Width = _side;
            own.Height = _side;
            own.HorizontalAlignment = HorizontalAlignment.Center;
            own.VerticalAlignment = VerticalAlignment.Center;
            _own = own;
            ScaleOf(own);
            Children.Add(own);
            _glyph.Visibility = Visibility.Collapsed;
        }
    }

    private void DropOwn()
    {
        if (_own is not null)
        {
            Children.Remove(_own);
            _own = null;
            if (_key?.StartsWith("own|", StringComparison.Ordinal) == true)
            {
                _key = null;
            }
        }
    }

    /// <summary>The picture laid in when it comes (the newest ask's): the glyph steps back for it.</summary>
    private async Task LoadAsync(Func<Task<Microsoft.UI.Xaml.Media.ImageSource?>> load, string key)
    {
        if (await _slot.LoadAsync(load).ConfigureAwait(true) && key == _key && _slot.Source is not null)
        {
            _glyph.Visibility = Visibility.Collapsed;
            Disc();
        }
    }
}
