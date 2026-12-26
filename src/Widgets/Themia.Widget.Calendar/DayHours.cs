namespace Themia.Widget.Calendar;

/// <summary>
/// [S-22925] [S-24012] The part of a day the week shows, from <paramref name="Starts"/> to <paramref name="Ends"/>, midnight as an end the day's own. Quarters of
/// an hour, an hour long at the least. Pure.
/// </summary>
public readonly record struct DayHours(TimeOnly Starts, TimeOnly Ends)
{
    /// <summary>The minutes an end is set by.</summary>
    public const int Step = 15;

    private const int Least = 60, Day = 24 * 60;

    /// <summary>A new week's: eight in the morning to midnight.</summary>
    public static DayHours Default { get; } = new(new TimeOnly(8, 0), TimeOnly.MinValue);

    /// <summary>The hour it starts at, 8.5 for half past eight.</summary>
    public double From => Minutes(Starts) / 60.0;

    /// <summary>The hour it ends at, 24 for midnight.</summary>
    public double To => EndMinutes(Ends) / 60.0;

    /// <summary>Whether it is a part of one day, on its steps and long enough.</summary>
    public bool Valid => OnStep(Starts) && OnStep(Ends) && EndMinutes(Ends) - Minutes(Starts) >= Least;

    /// <summary>Where <paramref name="hour"/> is of them, 0 to 1; one outside is at their edge.</summary>
    public double At(double hour) => Math.Clamp((hour - From) / (To - From), 0, 1);

    public bool Holds(double hour) => hour >= From && hour <= To;

    /// <summary>The same from <paramref name="time"/>, the nearest step; an end less than an hour after it moves along.</summary>
    public DayHours Starting(TimeOnly time)
    {
        var start = Math.Min(Nearest(time), Day - Least);
        return Of(start, Math.Max(EndMinutes(Ends), start + Least));
    }

    /// <summary>The same until <paramref name="time"/>, the nearest step; a start less than an hour before it moves along.</summary>
    public DayHours Ending(TimeOnly time)
    {
        var end = Math.Max(Nearest(time) is > 0 and var minutes ? minutes : Day, Least);
        return Of(Math.Min(Minutes(Starts), end - Least), end);
    }

    private static DayHours Of(int start, int end) => new(TimeOnly.MinValue.AddMinutes(start), TimeOnly.MinValue.AddMinutes(end));

    private static int Minutes(TimeOnly time) => (time.Hour * 60) + time.Minute;

    private static int EndMinutes(TimeOnly time) => Minutes(time) is > 0 and var minutes ? minutes : Day;

    private static int Nearest(TimeOnly time) => (Minutes(time) + (Step / 2)) / Step * Step;

    private static bool OnStep(TimeOnly time) => time.Ticks % (Step * TimeSpan.TicksPerMinute) == 0;
}
