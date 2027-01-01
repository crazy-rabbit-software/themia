using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.App.Shell;

/// <summary>[S-23711] The ground of the widget's full screen: this card's, over the whole display.</summary>
internal sealed partial class WidgetCard
{
    private FullScreenGround? _fullScreen;

    /// <summary>[S-23710] Whether the widget is full screen now.</summary>
    internal bool IsFullScreen => _fullScreen is not null;

    /// <summary>What the widget's full screen shows while it is open: the keys in it are this card's.</summary>
    internal FrameworkElement? FullScreenLayer => _fullScreen;

    /// <summary>[S-23713] End the widget's full screen, if it is open.</summary>
    internal void LeaveFullScreen() => _fullScreen?.Leave();

    /// <inheritdoc />
    IFullScreenGround? IWidgetSurface.OpenFullScreen(Action leave)
    {
        _fullScreen?.Leave();
        _fullScreen = new FullScreenGround(this, leave);
        _fullScreen.Paint();
        return _fullScreen;
    }

    /// <summary>
    /// The card's layers again, a display large, so the two are one colour at every place: its colour, under anything see-through
    /// the display's blurred wallpaper where it lies behind the card, a picture of the widget's own, the fill. Always opaque: where
    /// the card is see-through and nothing blurred lies under it, or it is Transparent, this is as near as an opaque ground comes. The card's
    /// edge effects (glass's rim, glow and lens, the border) and its grain are left out: they are a card's.
    /// </summary>
    private sealed partial class FullScreenGround : Grid, IItemPaletteOwner, IInkScopeOwner, IFullScreenGround
    {
        private readonly WidgetCard _card;
        private readonly Action _leave;
        private readonly Border _base = new();
        private readonly Image _wallpaper = new() { Stretch = Stretch.Fill, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        private readonly Border _picture = new();
        private readonly Border _fill = new();
        private readonly ContentPresenter _scope = new();

        public FullScreenGround(WidgetCard card, Action leave)
        {
            (_card, _leave) = (card, leave);
            _inks = new InkScope(_scope);
            foreach (var part in new UIElement[] { _base, _wallpaper, _picture, _fill, _scope })
            {
                Children.Add(part);
            }
        }

        private readonly InkScope _inks;

        public ItemPalette Items => _card.Items;

        public InkScope Inks => _inks;

        public FrameworkElement Layer => this;

        public FrameworkElement? Content
        {
            set => _scope.Content = value;
        }

        public void Leave() => _leave();

        public void Dispose()
        {
            _inks.Release();
            if (ReferenceEquals(_card._fullScreen, this))
            {
                _card._fullScreen = null;
            }
        }

        public void Paint()
        {
            var host = _card._host;
            var dark = DesignApplier.IsDark;
            var appWide = host.Design.Background;
            var fill = DesignLook.Card(
                FillChoice.Effective(appWide, WidgetGrounds.FullScreen(appWide, _card._preview?.Background ?? _card.Model.Background)), dark, _card.Frosted);

            var picture = _card._image.Background;
            var painted = BackgroundImage.Over(fill, _card._preview?.Background ?? _card.Model.Background, picture is not null);
            var blurred = _card._backdrop?.Picture;
            var shows = picture is null && DesignLook.SeenThrough(painted, _card.Glass) && blurred is not null;

            // Glass is as clear as on the card, less clear only where the rest of the display behind the text is harder to read on.
            var (brush, opacity) = _card.FillInk(painted, _card.Frosted ? _card.LightBehind() : null);
            if (_card.Frosted && _card._backdrop?.LightUnder(0, 0, 1, 1) is { } light)
            {
                opacity = Math.Max(opacity, _card.FillInk(painted, light).Opacity);
            }

            _base.Background = brush ?? (fill.Colour is { } own ? DesignApplier.UserBrush(HexColor.From(own.R, own.G, own.B)) : null);
            _wallpaper.Source = shows ? blurred : null;
            (_wallpaper.Width, _wallpaper.Height) = (host.Metrics.Display.Width, host.Metrics.Display.Height);
            _picture.Background = picture;
            _picture.Opacity = _card.ImageShows;
            (_fill.Background, _fill.Opacity) = (brush, opacity);

            // A popup is outside the tree that carries the theme, the language's flow and the design's font.
            RequestedTheme = dark ? ElementTheme.Dark : ElementTheme.Light;
            _inks.Set(BackgroundImage.InkDark(fill, painted, picture is not null ? _card.ImageShows : 0, dark), _card.OwnColours(picture is not null && !painted.Painted ? painted : fill));
            _scope.FlowDirection = _card.FlowDirection;
            if (DesignApplier.ContentFont is { } font)
            {
                _scope.FontFamily = font;
            }
            else
            {
                _scope.ClearValue(ContentPresenter.FontFamilyProperty);
            }
        }
    }
}
