using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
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
internal sealed partial class MoonView : Grid, IWidgetView, IWidgetSizeAware
{
    /// <summary>[S-11120] The moon at its phase: the item's own picture, in its lead's slot.</summary>
    private readonly SkyMoonDisc _disc = new();

    private readonly ItemFace _face;

    /// <summary>[S-20780] The picture and its words where the card holds no row, one block scaled as one.</summary>
    private readonly ReadingFit _fit = new() { Visibility = Visibility.Collapsed };
    private readonly SkyMoonDisc _large = new();
    private readonly TextBlock _phase = Family.Text(MoonForms.PhaseStep, ColourRole.TextPrimary);
    private readonly TextBlock _share = Family.Text(MoonForms.ShareStep, ColourRole.TextPrimary);
    private readonly TextBlock _next = Family.Text(MoonForms.NextStep, ColourRole.TextSecondary);
    private readonly TextBlock _day = Family.Text(MoonForms.NextStep, ColourRole.TextSecondary);
    private MoonFit _fitted;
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
        _face.Size(area);
        Lay();
    }

    /// <summary>[S-20780] The form the card holds, from its top edge: the block stands over the inset the card gives.</summary>
    private void Lay()
    {
        if (!_area.IsMeasured)
        {
            return;
        }

        var form = MoonForms.Fit(MoonForms.Words(Strings.Current), _area.Width, _area.Height + FamilySpace.Inset);
        var row = form.Form == MoonForm.Row;
        _face.Visibility = row ? Visibility.Visible : Visibility.Collapsed;
        _fit.Visibility = row ? Visibility.Collapsed : Visibility.Visible;
        _fit.Margin = new Thickness(form.InsetX, form.InsetY - FamilySpace.Inset, form.InsetX, form.InsetY);
        if (form.Form == MoonForm.Disc)
        {
            // Nothing to scale with it: the picture is drawn at its card's size.
            _large.Resize(Math.Floor(Math.Min(_area.Width - (2 * form.InsetX), _area.Height + FamilySpace.Inset - (2 * form.InsetY))));
        }

        if (form.Form == _fitted.Form)
        {
            return;
        }

        _fitted = form;
        _fit.Parts.Clear();
        (_large.Root.Parent as Panel)?.Children.Remove(_large.Root);
        foreach (var text in new[] { _phase, _share, _next, _day })
        {
            (text.Parent as Panel)?.Children.Remove(text);
        }

        if (row)
        {
            return;
        }

        if (form.Form != MoonForm.Disc)
        {
            _large.Resize(form.Disc);
        }

        TextBlock[] words = [.. form.Phase ? new[] { _phase } : [], .. form.Share ? new[] { _share } : [], .. form.Next ? new[] { _next, _day } : []];
        foreach (var text in words)
        {
            text.VerticalAlignment = VerticalAlignment.Center;
            text.HorizontalAlignment = HorizontalAlignment.Left;
        }

        _large.Root.Margin = form.Across || words.Length == 0 ? default : new Thickness(0, 0, 0, MoonForms.Gap(form.Form));
        if (!form.Across)
        {
            _fit.Parts.Add(_large.Root);
            foreach (var text in words)
            {
                _fit.Parts.Add(text);
            }

            return;
        }

        // Beside the disc the lines under each other; on a strip one after the other.
        var beside = form.Form is MoonForm.Beside or MoonForm.NameBeside;
        var lines = new StackPanel { Orientation = beside ? Orientation.Vertical : Orientation.Horizontal, Spacing = beside ? 0 : FamilySpace.S3, VerticalAlignment = VerticalAlignment.Center };
        foreach (var text in words)
        {
            lines.Children.Add(text);
        }

        _fit.Parts.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = MoonForms.Gap(form.Form), Children = { _large.Root, lines } });
    }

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
        _share.Text = Formatting.Percent(locale, moon.Illumination);
        _next.Text = MoonPhase.Label(locale, next.Name);

        // The day before a full moon reads as one already: its name stands once, over the day it is on.
        _next.Visibility = next.Name == moon.Name ? Visibility.Collapsed : Visibility.Visible;
        _day.Text = LocaleFormat.Date(locale, DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(next.At, TimeZoneInfo.Local).DateTime), DateStyle.MonthDay);
        _fit.Refit();

        var item = MoonLayout.Item(Strings.Current, _now, TimeZoneInfo.Local);
        ToolTipService.SetToolTip(this, item.Tooltip);
        _face.Show(item, new ItemDraw([], MoonLayout.Shape));
    }
}
