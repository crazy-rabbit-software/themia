using Themia.App.Services;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Moon;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21260] The moon where the observer is, computed offline: when it is full and whether it is up tonight in the weather
/// group's frame, over its real path of the night. What it says is <see cref="MoonSky"/> and <see cref="MoonWords"/>, where it
/// stands <see cref="AnswerPlan"/>; this view draws the disc and the path.
/// </summary>
internal sealed partial class MoonView : AnswerView
{
    private MoonConfig _config = new();
    private MoonSky? _sky;
    private MoonWords? _words;
    private IDisposable? _subscription;
    private DateTimeOffset _now = DateTimeOffset.Now;

    public MoonView(IWidgetHost host)
        : base(host, static () => MoonStr.WidgetsC_Moon_Label.Text())
    {
        Face.Picture = size => Disc(size, _sky?.Moon.Phase ?? 0);
        Face.Graph = Draw;
        Face.Lead = row => Disc(FamilyShape.Icon, row.Name == MoonStr.Moon_FullName.Text() ? 0.5 : 0);
    }

    /// <summary>[S-21265] A moon at a phase, as it is seen from the place: bright whether it is up or not, for it shows the phase.</summary>
    private Grid Disc(double size, double phase)
    {
        var disc = new SkyMoonDisc();
        disc.Resize(size);
        disc.Update(phase, southern: _config.EffectiveLatitude < 0, up: true);
        return disc.Root;
    }

    protected override void Start(Ticker ticker, WidgetConfig config)
    {
        // [S-1110] The texts follow the app's language. A static event: Stop unsubscribes.
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _subscription ??= ticker.Subscribe(((MoonConfig)config).TickInterval, () =>
        {
            _now = DateTimeOffset.Now;
            Refresh();
        });
    }

    protected override void Apply(WidgetConfig config)
    {
        _config = (MoonConfig)config;
        Refresh();
    }

    protected override void Stop()
    {
        Strings.Changed -= OnLanguage;
        _subscription?.Dispose();
        _subscription = null;
    }

    private void OnLanguage(Locale locale) => ApplyConfig(_config);

    private void Refresh()
    {
        _sky = MoonSky.Of(_now, _config.EffectiveLatitude, _config.EffectiveLongitude, TimeZoneInfo.Local);
        _words = MoonWords.Of(Strings.Current, _sky, TimeZoneInfo.Local);
        Show(MoonCard.Sheet(_words, _sky.Pass is not null), $"{_words.Answer[0]}\n{_words.Line[0]}");
    }

    /// <summary>
    /// [S-21263] The pass from its rise at the card's left edge to its set at the right one: the accent over its wash while the
    /// sky is dark, quiet while it is light; a dot at now while it is up.
    /// </summary>
    private void Draw(AnswerGraph graph)
    {
        if (_sky is not { Pass: { } pass } sky || _words is not { } words)
        {
            return;
        }

        var room = SkyTrack.Rise(graph.Width, graph.Foot - FamilySpace.S2);
        var path = SkyTrack.Points(pass, at => MoonSky.Altitude(at, _config.EffectiveLatitude, _config.EffectiveLongitude), MoonPhase.RiseAltitudeDegrees)
            .Select(p => new ChartPoint(p.X * graph.Width, graph.Foot - (p.Y * room))).ToArray();
        graph.Line(path, ColourRole.TextTertiary);
        foreach (var dark in sky.DarkOnPass)
        {
            var (from, to) = (pass.ShareOf(dark.From) * graph.Width, pass.ShareOf(dark.To) * graph.Width);
            var within = new Rect(from, 0, Math.Max(0, to - from), graph.Height);
            graph.Wash(path, ColourRole.Accent, within: within);
            graph.Line(path, ColourRole.Accent, within);
        }

        if (sky.Tonight == MoonTonight.Up)
        {
            var at = Math.Clamp(pass.ShareOf(sky.Now), 0, 1) * (path.Length - 1);
            var before = Math.Min((int)at, path.Length - 2);
            var share = at - before;
            var dark = sky.DarkOnPass.Any(d => d.Holds(sky.Now));
            graph.Dot(
                path[before].X + ((path[before + 1].X - path[before].X) * share),
                path[before].Y + ((path[before + 1].Y - path[before].Y) * share),
                dark ? ColourRole.Accent : ColourRole.TextTertiary);
        }

        var midnight = Midnight(pass);
        var middle = midnight is { } m ? pass.ShareOf(m) * graph.Width : graph.Width / 2;
        if (sky.AllNight && graph.Tall)
        {
            graph.Words(MoonStr.Moon_AllNight.Text(), middle, graph.Foot - FamilySpace.S1 - AnswerType.Caption.LineHeight, ColourRole.TextSecondary);
        }

        graph.Axis(
        [
            new AnswerLabel(graph.Inset, MoonStr.Moon_Axis_Rise.Text(), AnswerAnchor.Start, Held: true),
            new AnswerLabel(graph.Width - graph.Inset, words.SetLabel[graph.Width >= MoonCard.SetTimeFrom ? 0 : 1], AnswerAnchor.End, Held: true),
            .. midnight is not null && graph.Width >= MoonCard.MidnightFrom ? (AnswerLabel[])[new AnswerLabel(middle, MoonStr.Moon_Axis_Midnight.Text())] : [],
        ]);
    }

    /// <summary>The midnight the pass holds; none for one between two.</summary>
    private static DateTimeOffset? Midnight(SkySpan pass)
    {
        var day = TimeZoneInfo.ConvertTime(pass.From, TimeZoneInfo.Local).Date.AddDays(1);
        var midnight = new DateTimeOffset(day, TimeZoneInfo.Local.GetUtcOffset(day));
        return pass.Holds(midnight) ? midnight : null;
    }
}
