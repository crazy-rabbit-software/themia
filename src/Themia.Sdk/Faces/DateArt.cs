using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Faces;

/// <summary>[S-22982] The date's drawn faces.</summary>
public enum DateArtLook
{
    BigDay,
    Stack,
    Cropped,
    Line,
    Outline,
    Columns,
    DeskCalendar,
    Block,
    Flip,
    Wheels,
    Watch,
    Dots,
    Digital,
    Stamp,
    Week,
    Neighbours,
    Month,
    YearRing,
    Rings,
}

/// <summary>[S-22992] A wheel of a date: what stands before, now and after, whole and cut short.</summary>
public sealed record DateWheel(DateText Whole, DateText Cut, string Before, string BeforeCut, string After, string AfterCut);

/// <summary>[S-22997] A day beside today: its shortest weekday and its number.</summary>
public readonly record struct DateNear(string Name, string Day);

/// <summary>
/// [S-22982] What the drawn faces say of a day beside <see cref="DateSays"/>. The cut names are the short ones without the point some languages end them
/// in; <paramref name="Near"/>: the six days before today, today, and the six after; <paramref name="WeekFrom"/>: which of them begins this week;
/// <paramref name="Capitals"/>: a word in the language's capitals, as printed things have it; <paramref name="Lead"/>: the empty days before the month's first in its first week.
/// </summary>
public sealed record DateArtSays(
    DateSays Says,
    DateText WeekdayCut,
    DateText MonthCut,
    DateText YearDay,
    DateText WeekdayMonth,
    DateText WeekdayMonthCut,
    DateText YearShare,
    DateText WeekShare,
    DateWheel WeekdayWheel,
    DateWheel DayWheel,
    DateWheel MonthWheel,
    IReadOnlyList<DateNear> Near,
    string NearWidest,
    int WeekFrom,
    IReadOnlyList<string> Month,
    int Lead,
    DateOnly Day,
    bool DayFirst,
    Func<string, string> Capitals)
{
    public const int Today = 6;

    public int DaysInYear => DateTime.IsLeapYear(Day.Year) ? 366 : 365;
}

/// <summary>
/// [S-22982] The date as a picture: each look's marks for a card's width and height, as large as the card holds, every text held to the language's widest so
/// no day moves it. Where a look has no room for its words it says null, and the card shows the small date every style shares. Pure.
/// </summary>
public static partial class DateArt
{
    public static ArtPlan? Of(DateArtLook look, DateArtSays says, double width, double height, bool bare, Func<string, TypeStep, double> measure, FacePlace place = FacePlace.Middle)
    {
        var laying = new Laying(says, width, height, bare, measure, place);
        if (laying.Wide < 24 || laying.High < 12)
        {
            return null;
        }

        return look switch
        {
            DateArtLook.BigDay => laying.BigDay(),
            DateArtLook.Stack => laying.Stack(),
            DateArtLook.Cropped => laying.Cropped(),
            DateArtLook.Line => laying.Line(),
            DateArtLook.Outline => laying.Outline(),
            DateArtLook.Columns => laying.Columns(),
            DateArtLook.DeskCalendar => laying.DeskCalendar(),
            DateArtLook.Block => laying.Block(),
            DateArtLook.Flip => laying.Flip(),
            DateArtLook.Wheels => laying.Wheels(),
            DateArtLook.Watch => laying.Watch(),
            DateArtLook.Dots => laying.Dots(),
            DateArtLook.Digital => laying.Digital(),
            DateArtLook.Stamp => laying.Stamp(),
            DateArtLook.Week => laying.Week(),
            DateArtLook.Neighbours => laying.Neighbours(),
            DateArtLook.Month => laying.Month(),
            DateArtLook.YearRing => laying.YearRing(),
            _ => laying.Rings(),
        };
    }

    private sealed partial class Laying(DateArtSays art, double w, double h, bool bare, Func<string, TypeStep, double> measure, FacePlace place)
    {
        private readonly double _x = FaceRules.SideOf(w, bare);
        private readonly double _y = FaceRules.FootOf(h, bare);
        private readonly double _w = Math.Floor(w - (2 * FaceRules.SideOf(w, bare)));
        private readonly double _h = Math.Floor(h - (2 * FaceRules.FootOf(h, bare)));
        private readonly DateSays _says = art.Says;
        private readonly List<ArtMark> _marks = [];

        public double Wide => _w;

        public double High => _h;

        private const ColourRole Primary = ColourRole.TextPrimary, Quiet = ColourRole.TextSecondary, Dim = ColourRole.TextTertiary, Accent = ColourRole.Accent, Track = ColourRole.Track;

        /// <summary>How strong what is past stands beside today.</summary>
        private const double Faded = 0.5;

        private static TypeStep Step(double size, bool strong) => FamilyType.Fitted(size, strong);

        private double Held(DateText text, double size, bool strong) => Math.Max(measure(text.Now, Step(size, strong)), measure(text.Widest, Step(size, strong)));

        /// <summary>The largest whole size up to <paramref name="most"/> on which <paramref name="text"/> is no wider than <paramref name="room"/>.</summary>
        private double Fit(DateText text, double most, double room, bool strong)
        {
            var size = Math.Floor(most);
            while (size > 0 && Held(text, size, strong) is var wide && wide > room)
            {
                size = Math.Min(size - 1, Math.Floor(size * room / wide));
            }

            return size;
        }

        private void Say(string part, DateText text, double x, double middle, double width, double size, bool strong, ColourRole role, FacePlace at, double strength = 1)
            => _marks.Add(new ArtText(part, text.Now, x, middle, width, Step(size, strong), role, at, Held(text, size, strong), Strength: strength));

        private void Fill(double x, double y, double width, double height, double radius, ColourRole role, double strength = 1)
            => _marks.Add(new ArtBlock(new(x, y, width, height), radius, radius, role, strength));

        /// <summary>A name in capitals, as it is printed on the thing.</summary>
        private DateText Caps(DateText text) => new(art.Capitals(text.Now), art.Capitals(text.Widest));

        private double Begin(double wide) => FaceRules.Begin(_x, _w, wide, place);

        private double Centre(double high) => _y + Math.Max(0, Math.Floor((_h - high) / 2));

        private ArtPlan Done(bool turned = false, bool clips = false) => new([.. _marks], turned, clips);
    }
}
