using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Localization;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Schedule;

/// <summary>
/// [S-21866] [S-21867] A day's track drawn (<see cref="DayTrack"/>): the rail, the events on it, now, and the hours under it where asked. Its box
/// starts <see cref="DayTrack.NowOver"/> over the events, for the now mark, or less where lines stand close to it; <see cref="HeightOf"/> says how high it is.
/// </summary>
public sealed partial class DayTrackView : SchedulePanel
{
    private readonly TextRuler _ruler = new();
    private readonly Border _rail = new() { Background = Family.Brush(ColourRole.Track) };
    private readonly Border _whole = new();
    private readonly Border _now = new() { Background = Family.Brush(ColourRole.TextPrimary) };
    private readonly List<Border> _marks = [];
    private readonly List<TextBlock> _hours = [];
    private DayTrack? _track;
    private double _thick = DayTrack.Mark;
    private double _over = DayTrack.NowOver;
    private bool _axis;

    public DayTrackView() => IsHitTestVisible = false;

    /// <summary>The height of a track with events <paramref name="mark"/> high, with its hours under it or without.</summary>
    public static double HeightOf(double mark = DayTrack.Mark, bool axis = false)
        => mark + (2 * DayTrack.NowOver) + (axis ? AxisGap + Math.Ceiling(FamilyType.Caption.LineHeight) : 0);

    /// <summary>From the now mark's foot to the hours: they stand 4 under the events.</summary>
    private const double AxisGap = FamilySpace.S1 - DayTrack.NowOver;

    /// <summary>Show <paramref name="track"/>, its events <paramref name="mark"/> high, the hours under it with <paramref name="axis"/>; the mark of now stands <paramref name="over"/> over and under the events.</summary>
    public void Show(DayTrack track, double mark = DayTrack.Mark, bool axis = false, double over = DayTrack.NowOver)
    {
        ArgumentNullException.ThrowIfNull(track);
        _track = track;
        _thick = mark;
        _axis = axis;
        _over = over;
        Changed();
    }

    protected override void Write(double width, double height)
    {
        if (_track is not { } track)
        {
            return;
        }

        var top = _over;
        var rail = Math.Min(DayTrack.Rail, _thick);
        var line = new GraphBox(0, top + ((_thick - rail) / 2), width, rail);
        _rail.CornerRadius = _whole.CornerRadius = Family.Round(rail, rail);
        Stand(_rail, line);
        if (track.AllDay is { } whole)
        {
            _whole.Background = EventColours.Of(whole.Colour);
            _whole.Opacity = whole.Over ? DayTrack.AllDayOverShade : DayTrack.AllDayShade;
            Stand(_whole, line);
        }

        for (var i = 0; i < track.Marks.Count; i++)
        {
            while (_marks.Count <= i)
            {
                _marks.Add(new Border());
            }

            var (mark, part) = (track.Marks[i], _marks[i]);
            var (x, wide) = DayTrack.Place(mark, width);
            part.Background = EventColours.Of(mark.Colour);
            part.Opacity = mark.Over ? DayTrack.OverShade : 1;
            part.CornerRadius = Family.Round(Math.Min(wide, FamilyShape.Radius), Math.Min(_thick, FamilyShape.Radius));
            Stand(part, new GraphBox(x, top, wide, _thick));
        }

        if (track.Now is { } now)
        {
            _now.CornerRadius = Family.Round(DayTrack.NowWide, _thick);
            var at = Math.Clamp(Math.Round(now * width) - (DayTrack.NowWide / 2), 0, Math.Max(0, width - DayTrack.NowWide));
            Canvas.SetZIndex(_now, 1);
            Stand(_now, new GraphBox(at, 0, DayTrack.NowWide, _thick + (2 * _over)));
        }

        if (_axis)
        {
            Axis(track, width, top + _thick + FamilySpace.S1);
        }
    }

    private void Axis(DayTrack track, double width, double top)
    {
        var label = Math.Max(_ruler.Wide(LocaleFormat.Hour(Strings.Current, 22), FamilyType.Caption), _ruler.Wide(LocaleFormat.Hour(Strings.Current, 10), FamilyType.Caption));
        var hours = DayTrack.Hours(track.Span, width, label + FamilySpace.S2, Strings.Current);
        var line = Math.Ceiling(FamilyType.Caption.LineHeight);
        for (var i = 0; i < hours.Count; i++)
        {
            while (_hours.Count <= i)
            {
                var text = Family.Text(FamilyType.Caption, ColourRole.TextTertiary);
                Family.Figures(text);
                _hours.Add(text);
            }

            var wide = _ruler.Wide(hours[i].Text, FamilyType.Caption);
            var x = i == 0 ? 0 : i == hours.Count - 1 ? width - wide : Math.Round((hours[i].At * width) - (wide / 2));
            _hours[i].Text = hours[i].Text;
            Stand(_hours[i], new GraphBox(x, top, wide, line));
        }
    }
}
