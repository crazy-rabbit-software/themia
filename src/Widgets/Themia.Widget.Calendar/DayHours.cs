namespace Themia.Widget.Calendar;

/// <summary>[S-22925] The hours of a day the week shows, from <paramref name="From"/> to <paramref name="To"/> (24 is midnight at its end). Pure.</summary>
public readonly record struct DayHours(int From, int To)
{
    /// <summary>A new week's: eight in the morning to midnight.</summary>
    public static DayHours Default { get; } = new(8, 24);

    /// <summary>Whether they are hours of one day, an hour at the least.</summary>
    public bool Valid => From >= 0 && To <= 24 && From < To;

    /// <summary>Where <paramref name="hour"/> is of them, 0 to 1; one outside is at their edge.</summary>
    public double At(double hour) => Math.Clamp((hour - From) / (To - From), 0, 1);

    public bool Holds(double hour) => hour >= From && hour <= To;

    /// <summary>The same from <paramref name="hour"/>; an end that is not after it moves along.</summary>
    public DayHours Starting(int hour) => new(Math.Clamp(hour, 0, 23), Math.Max(To, Math.Clamp(hour, 0, 23) + 1));

    /// <summary>The same until <paramref name="hour"/>; a start that is not before it moves along.</summary>
    public DayHours Ending(int hour) => new(Math.Min(From, Math.Clamp(hour, 1, 24) - 1), Math.Clamp(hour, 1, 24));
}
