using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-20849] A list of files as its items' icons (<see cref="MarkForms"/>): in cells, the last saying how many more there are, or in
/// one line after the list's name and before its count. A double-click on an icon opens its item.
/// </summary>
public sealed partial class MarksView : Grid
{
    private readonly TextBlock _title = Family.Text(FamilyType.BodyStrong, ColourRole.TextPrimary);
    private readonly TextBlock _count = Family.Text(FamilyType.BodyStrong, ColourRole.TextPrimary);
    private readonly Canvas _icons = new();
    private readonly List<(string Name, FrameworkElement Icon, Border Cell)> _made = [];

    private Func<int, FrameworkElement>? _icon;
    private IReadOnlyList<string> _names = [];
    private string _key = string.Empty;

    public MarksView()
    {
        foreach (var text in new[] { _title, _count })
        {
            text.TextWrapping = TextWrapping.NoWrap;
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            text.VerticalAlignment = VerticalAlignment.Center;
        }

        _title.HorizontalAlignment = HorizontalAlignment.Left;
        _count.HorizontalAlignment = HorizontalAlignment.Right;
        _icons.HorizontalAlignment = HorizontalAlignment.Left;
        _icons.VerticalAlignment = VerticalAlignment.Top;
        Children.Add(_title);
        Children.Add(_icons);
        Children.Add(_count);
    }

    /// <summary>Open the item at an index: a double-click on its icon.</summary>
    public Action<int>? Open { get; set; }

    /// <summary>The items by <paramref name="names"/>, each one's icon made by <paramref name="icon"/> as it comes into sight; <paramref name="key"/> changes when an icon would be another.</summary>
    public void Show(IReadOnlyList<string> names, Func<int, FrameworkElement> icon, string key)
    {
        if (key == _key && names.SequenceEqual(_names))
        {
            return;
        }

        (_names, _icon, _key) = (names, icon, key);
        _made.Clear();
        _icons.Children.Clear();
    }

    /// <summary>In one line of a box <paramref name="width"/> by <paramref name="height"/>: <paramref name="title"/>, the icons that fit, <paramref name="count"/>.</summary>
    public void Strip(string title, string count, double width, double height)
    {
        // The larger type only where the name stays whole in it: a taller line never cuts what a lower one shows.
        var least = MarkForms.StripPitch * (MarkForms.Least - 1);
        if (height < FamilyShape.Row1 || !Set(FamilyType.Body))
        {
            Set(FamilyType.Caption);
        }

        var ends = _count.DesiredSize.Width;

        bool Set(TypeStep step)
        {
            foreach (var (text, words) in new[] { (_title, title), (_count, count) })
            {
                Family.Step(text, step);
                text.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
                text.Text = words;
                text.Visibility = Visibility.Visible;
                text.Margin = new Thickness(FamilySpace.Inset, 0, FamilySpace.Inset, 0);
                text.MaxWidth = double.PositiveInfinity;
                text.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            }

            return _title.DesiredSize.Width + _count.DesiredSize.Width + least <= width;
        }

        _title.MaxWidth = Math.Max(0, Math.Min(_title.DesiredSize.Width, width - ends - least) - (2 * FamilySpace.Inset));
        var from = _title.MaxWidth + (2 * FamilySpace.Inset);
        var fits = Math.Max(0, (int)Math.Floor((width - from - ends + LayoutMath.Tolerance) / MarkForms.StripPitch));
        Lay(Math.Min(fits, _names.Count), i => (from + (i * MarkForms.StripPitch), 0), MarkForms.StripPitch, height, more: 0);
    }

    /// <summary>In the cells of a box <paramref name="width"/> by <paramref name="height"/>, under a title bar (<paramref name="titled"/>) or alone.</summary>
    public void Cells(double width, double height, double side, bool titled, double scale)
    {
        _title.Visibility = _count.Visibility = Visibility.Collapsed;
        var grid = MarkForms.Cells(titled ? width - FamilySpace.Inset : width, height, side, scale);
        var start = MarkForms.Start(grid, width, titled);
        var holds = grid.Visible;
        var shown = _names.Count > holds ? holds - 1 : _names.Count;
        Lay(shown, i => (start + grid.Left(i % grid.Columns), grid.Top(i / grid.Columns)), grid.Width, grid.Height, _names.Count - shown);
    }

    private void Lay(int shown, Func<int, (double X, double Y)> at, double width, double height, int more)
    {
        while (_made.Count < shown && _icon is { } make)
        {
            var i = _made.Count;
            var icon = make(i);
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.VerticalAlignment = VerticalAlignment.Center;
            var cell = new Border { Child = icon, Background = Family.Brush(ColourRole.Clear) };
            ToolTipService.SetToolTip(cell, _names[i]);
            cell.DoubleTapped += (_, args) =>
            {
                if (Open is { } open)
                {
                    args.Handled = true;
                    open(i);
                }
            };
            _made.Add((_names[i], icon, cell));
            _icons.Children.Add(cell);
        }

        for (var i = 0; i < _made.Count; i++)
        {
            var cell = _made[i].Cell;
            cell.Visibility = i < shown ? Visibility.Visible : Visibility.Collapsed;
            Put(cell, at(i));
        }

        if (more > 0)
        {
            if (_more.Parent is null)
            {
                _icons.Children.Add(_more);
            }

            ((TextBlock)_more.Child).Text = $"+{LocaleText(more)}";
            Put(_more, at(shown));
        }

        _more.Visibility = more > 0 ? Visibility.Visible : Visibility.Collapsed;

        void Put(FrameworkElement cell, (double X, double Y) place)
        {
            (cell.Width, cell.Height) = (width, height);
            Canvas.SetLeft(cell, place.X);
            Canvas.SetTop(cell, place.Y);
        }
    }

    private static string LocaleText(int count) => Themia.Core.Localization.LocaleFormat.Integer(count);

    /// <summary>The last cell where there are more items than cells: how many.</summary>
    private readonly Border _more = new()
    {
        Child = Centred(Family.Text(FamilyType.Caption, ColourRole.TextSecondary)),
        Background = Family.Brush(ColourRole.Clear),
    };

    private static TextBlock Centred(TextBlock text)
    {
        text.HorizontalAlignment = HorizontalAlignment.Center;
        text.VerticalAlignment = VerticalAlignment.Center;
        text.TextWrapping = TextWrapping.NoWrap;
        return text;
    }
}
