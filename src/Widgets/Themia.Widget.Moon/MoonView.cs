using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11120] The moon where the observer is, computed offline: one item of the item base (<see cref="ItemFace"/>, as
/// the battery's; <see cref="MoonLayout.Item"/>): the moon drawn at its phase as its lead (<see cref="SkyMoonDisc"/>, mirrored
/// for a southern observer and a role lower while below the horizon, [S-169]), the phase's name, the next full or new moon,
/// how much is lit at its end and as its bar. [S-20780] In a card of another shape than a row's, the moon as large as its words
/// leave it (<see cref="MoonForms"/>). The rise and set are the moon times' atom.
/// </summary>
internal sealed partial class MoonView : Grid, IWidgetView, IWidgetSizeAware, IWidgetInset, IWidgetTopEdge, IWidgetGroundAware
{
    /// <summary>[S-20768] On a Transparent ground the moon fills the whole card.</summary>
    public ContentInset Inset => _bare ? ContentInset.None : ContentInset.Face;

    /// <summary>[S-20768] A Transparent card has no top inset to give.</summary>
    public bool OwnsTopEdge => _bare;

    private bool _bare;

    /// <summary>[S-20768] The ground it stands on changed.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        var bare = ground == WidgetGround.Transparent;
        if (bare != _bare)
        {
            _bare = bare;
            Lay();
        }
    }

    /// <summary>[S-11120] The moon at its phase: the item's own picture, in its lead's slot.</summary>
    private readonly SkyMoonDisc _disc = new();

    private readonly ItemFace _face;

    /// <summary>[S-20780] The picture and its words where the card holds no row, one block scaled as one.</summary>
    private readonly ReadingFit _fit = new() { Visibility = Visibility.Collapsed };
    private readonly SkyMoonDisc _large = new();
    private readonly TextBlock _phase = Family.Text(FamilyType.BodyStrong, ColourRole.TextPrimary);
    private readonly TextBlock _share = Family.Text(FamilyType.Body, ColourRole.TextPrimary);
    private readonly TextBlock _next = Family.Text(FamilyType.Body, ColourRole.TextSecondary);
    private MoonForm? _form;
    private WidgetArea _area;

    private MoonConfig _config = new();

    private Ticker? _ticker;
    private IDisposable? _subscription;
    private DateTimeOffset _now = DateTimeOffset.Now;

    public MoonView(IWidgetHost host)
    {
        // [S-11120] The moon at the item's glyph size (28), centred in its lead's slot.
        _disc.Resize(FamilyType.Big28.FontSize);
        _disc.Root.HorizontalAlignment = HorizontalAlignment.Center;
        _disc.Root.VerticalAlignment = VerticalAlignment.Center;
        _face = new ItemFace(host);
        _face.List.Alone = true;
        _face.List.Lead = (lead, side) => lead.Key == MoonLayout.LeadKey ? Own() : null;

        Children.Add(_face);
        Children.Add(_fit);
    }

    /// <summary>The disc in a holder of the slot's size (a picture leaves its old holder first).</summary>
    private Grid Own()
    {
        (_disc.Root.Parent as Panel)?.Children.Remove(_disc.Root);
        return new Grid { Children = { _disc.Root } };
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;

        // [S-1110] The texts follow the app's language. A static event: Detach unsubscribes.
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        ApplyConfig(config);
    }

    private void OnLanguage(Locale locale)
    {
        Lay();
        Refresh();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as MoonConfig ?? new MoonConfig();

        // One cadence for good: the config cannot change it, so subscribe once.
        _subscription ??= _ticker?.Subscribe(_config.TickInterval, Tick);
        Refresh();
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _subscription?.Dispose();
        _subscription = null;
    }

    private void Tick()
    {
        _now = DateTimeOffset.Now;
        Refresh();
    }

    /// <summary>The card's word on its room: the item's, or the form's that stands there in its place.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Lay();
    }

    /// <summary>[S-20780] The form the card holds, from its top edge: the block stands over the inset the card gives.</summary>
    private void Lay()
    {
        if (!_area.IsMeasured)
        {
            return;
        }

        var over = _bare ? 0 : FamilySpace.Inset;
        var words = MoonForms.Words(Strings.Current, Ems);
        var natural = MoonLayout.Sizing(_config).Natural;
        var form = MoonForms.Fit(words, _area.Width, _area.Height + over, (natural.Width, natural.Height), _bare ? FormGrowth.NoInset : FormGrowth.InsetAt);
        var row = form.Form == MoonForm.Row;
        _face.Visibility = row ? Visibility.Visible : Visibility.Collapsed;
        _fit.Visibility = row ? Visibility.Collapsed : Visibility.Visible;
        if (row)
        {
            // The item keeps the family's inset itself: on no card its box reaches that far over the edges.
            _face.Margin = _bare ? new Thickness(-FamilySpace.Inset, FamilySpace.Inset, -FamilySpace.Inset, 0) : default;
            _face.Size(_bare ? _area with { Width = _area.Width + (2 * FamilySpace.Inset), Height = _area.Height - FamilySpace.Inset } : _area);
        }

        _fit.Margin = new Thickness(form.InsetX, form.InsetY - over, form.InsetX, form.InsetY);
        _fit.Most = form.Scale;
        var look = MoonForms.Of(form.Form);
        if (form.Form == MoonForm.Disc)
        {
            // Nothing to scale with it: the picture is drawn at its card's size.
            // An even side: a disc centred on half a DIP is drawn with a hair across it (20 x 20).
            _large.Resize(2 * Math.Floor(look.Disc * form.Scale / 2));
            _fit.Most = 1;
        }

        _phase.MaxWidth = look.Wrapped ? MoonForms.Set(words, look) : double.PositiveInfinity;
        if (form.Form == _form)
        {
            return;
        }

        _form = form.Form;
        _fit.Parts.Clear();
        (_large.Root.Parent as Panel)?.Children.Remove(_large.Root);
        foreach (var text in new[] { _phase, _share, _next })
        {
            (text.Parent as Panel)?.Children.Remove(text);
        }

        if (row)
        {
            return;
        }

        if (form.Form != MoonForm.Disc)
        {
            _large.Resize(look.Disc);
        }

        var lines = new List<TextBlock>();
        foreach (var (text, step) in new[] { (_phase, look.Phase), (_share, look.Share), (_next, look.Next) })
        {
            if (step is { } own)
            {
                Family.Step(text, own);
                text.VerticalAlignment = VerticalAlignment.Center;
                text.HorizontalAlignment = HorizontalAlignment.Left;
                lines.Add(text);
            }
        }

        _phase.TextWrapping = look.Wrapped ? TextWrapping.Wrap : TextWrapping.NoWrap;
        _phase.TextAlignment = look.Across ? TextAlignment.Left : TextAlignment.Center;
        _large.Root.Margin = look.Across || lines.Count == 0 ? default : new Thickness(0, 0, 0, look.Gap);
        if (!look.Across)
        {
            _fit.Parts.Add(_large.Root);
            foreach (var text in lines)
            {
                _fit.Parts.Add(text);
            }

            return;
        }

        // Beside the disc the lines under each other; on a strip one after the other.
        var strip = form.Form is MoonForm.Line or MoonForm.ShareLine;
        var said = new StackPanel { Orientation = strip ? Orientation.Horizontal : Orientation.Vertical, Spacing = strip ? MoonForms.WordGap : 0, VerticalAlignment = VerticalAlignment.Center };
        foreach (var text in lines)
        {
            said.Children.Add(text);
        }

        _fit.Parts.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = look.Gap, Children = { _large.Root, said } });
    }

    /// <summary>The width of <paramref name="text"/> as it is drawn, for each DIP of its size.</summary>
    private double Ems(string text)
    {
        Family.Step(_probe, FamilyType.BodyStrong);
        return Wrapped.Measure(_probe, text, double.PositiveInfinity).Width / FamilyType.BodyStrong.FontSize;
    }

    private readonly TextBlock _probe = new();

    /// <summary>Recompute the readout. Called on a tick, a config change and a language change.</summary>
    private void Refresh()
    {
        var latitude = _config.EffectiveLatitude;
        var longitude = _config.EffectiveLongitude;
        var up = SkyPath.PositionOf(MoonPhase.SublunarPoint(_now), latitude, longitude).Up;
        var moon = MoonPhase.At(_now);
        _disc.Update(moon.Phase, latitude < 0, up);
        _large.Update(moon.Phase, latitude < 0, up);

        var locale = Strings.Current;
        var next = MoonPhase.NextMajor(_now);
        _phase.Text = MoonPhase.Label(locale, moon.Name);
        _share.Text = MoonForms.Share(locale, moon.Illumination);

        // The day before a full moon reads as one already: its name stands once, over the day it is on.
        _next.Text = MoonLayout.Upcoming(locale, moon.Name, next, TimeZoneInfo.Local);
        _fit.Refit();

        var item = MoonLayout.Item(Strings.Current, _now, TimeZoneInfo.Local);
        ToolTipService.SetToolTip(this, item.Tooltip);
        _face.Show(item, new ItemDraw([], MoonLayout.Shape));
    }
}
