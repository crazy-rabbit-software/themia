using System.Globalization;

namespace Themia.Widget.Character;

/// <summary>[S-10202] How a character feels, which its face, its motion and its emotes show.</summary>
public enum CharacterMood
{
    /// <summary>Awake, nothing near: it breathes, blinks and watches the pointer.</summary>
    Idle,

    /// <summary>The pointer is near: wide eyes, a small round mouth, watching it.</summary>
    Curious,

    /// <summary>The pointer is over it: happy eyes, a grin, its cheeks lit.</summary>
    Happy,

    /// <summary>Clicked or stroked: it jumps, hearts rise.</summary>
    Excited,

    /// <summary>Nothing has moved for a while: half-shut eyes, slow breath.</summary>
    Sleepy,

    /// <summary>Nothing has moved for longer: eyes shut, a Z rising.</summary>
    Asleep,

    /// <summary>Woken by the pointer: a hop, wide eyes, an exclamation.</summary>
    Startled,
}

/// <summary>Where the pupils look: each axis -1..1 of their travel.</summary>
public readonly record struct CharacterGaze(double X, double Y);

/// <summary>
/// [S-10202] [S-10203] A character's mind: every pointer move over the display, a click and the time passing set its mood
/// (owner, 2026-12-06: "a widget that can show animated characters that also interact with your mouse"). Pure: the view tells it
/// what happened and when, asks the mood and when to ask again (<see cref="NextChange"/>: one timer, never a poll).
/// </summary>
public sealed class CharacterBrain
{
    /// <summary>How long without a pointer move nearby before it gets sleepy, and asleep.</summary>
    public static readonly TimeSpan SleepyAfter = TimeSpan.FromSeconds(40);

    public static readonly TimeSpan AsleepAfter = TimeSpan.FromSeconds(90);

    /// <summary>How long a click's or a stroke's joy, and a waking start, last.</summary>
    public static readonly TimeSpan ExcitedFor = TimeSpan.FromSeconds(1.6);

    public static readonly TimeSpan StartledFor = TimeSpan.FromSeconds(0.9);

    /// <summary>The turns of a stroke over it (left, right, left …) inside <see cref="StrokeWindow"/> that make it a pat.</summary>
    public const int StrokeTurns = 3;

    public static readonly TimeSpan StrokeWindow = TimeSpan.FromSeconds(1.5);

    /// <summary>How near the pointer is "near", in the character's own sizes from its middle.</summary>
    public const double Near = 1.5;

    private DateTimeOffset _lastNear;
    private DateTimeOffset? _until;
    private CharacterMood _passing;
    private bool _over;
    private bool _near;
    private double? _lastX;
    private int _direction;
    private readonly List<DateTimeOffset> _turns = [];

    public CharacterBrain(DateTimeOffset now)
    {
        _lastNear = now;
    }

    public CharacterMood Mood { get; private set; } = CharacterMood.Idle;

    /// <summary>
    /// The pointer moved to (<paramref name="dx"/>, <paramref name="dy"/>) from the character's middle, in DIPs, the character
    /// <paramref name="size"/> DIPs across.
    /// </summary>
    public CharacterMood Moved(double dx, double dy, double size, DateTimeOffset now)
    {
        var reach = Math.Max(1, size);
        var distance = Math.Sqrt((dx * dx) + (dy * dy)) / reach;
        _over = Math.Abs(dx) <= reach / 2 && Math.Abs(dy) <= reach / 2;
        _near = distance <= Near;
        if (!_near)
        {
            _lastX = null;
            return Settle(now);
        }

        var waking = Mood is CharacterMood.Sleepy or CharacterMood.Asleep;
        _lastNear = now;
        if (waking)
        {
            return Pass(CharacterMood.Startled, StartledFor, now);
        }

        if (_over && Stroked(dx, now))
        {
            return Pass(CharacterMood.Excited, ExcitedFor, now);
        }

        return Settle(now);
    }

    /// <summary>The pointer left the display: it is neither over nor near any more.</summary>
    public CharacterMood Left(DateTimeOffset now)
    {
        _over = _near = false;
        _lastX = null;
        return Settle(now);
    }

    /// <summary>It was clicked: joy (a jump, hearts), whatever it felt.</summary>
    public CharacterMood Clicked(DateTimeOffset now)
    {
        _lastNear = now;
        return Pass(CharacterMood.Excited, ExcitedFor, now);
    }

    /// <summary>Time passed: a passing mood ends, sleep comes.</summary>
    public CharacterMood Tick(DateTimeOffset now) => Settle(now);

    /// <summary>When the mood changes by itself next (a passing mood ending, sleep coming); null: not until something happens.</summary>
    public DateTimeOffset? NextChange(DateTimeOffset now)
    {
        if (_until is { } until && until > now)
        {
            return until;
        }

        if (_near)
        {
            return null;
        }

        var sleepy = _lastNear + SleepyAfter;
        var asleep = _lastNear + AsleepAfter;
        return sleepy > now ? sleepy : asleep > now ? asleep : null;
    }

    private CharacterMood Pass(CharacterMood mood, TimeSpan length, DateTimeOffset now)
    {
        _passing = mood;
        _until = now + length;
        return Mood = mood;
    }

    private CharacterMood Settle(DateTimeOffset now)
    {
        if (_until is { } until && until > now)
        {
            return Mood = _passing;
        }

        _until = null;
        if (_over)
        {
            return Mood = CharacterMood.Happy;
        }

        if (_near)
        {
            return Mood = CharacterMood.Curious;
        }

        var quiet = now - _lastNear;
        return Mood = quiet >= AsleepAfter ? CharacterMood.Asleep : quiet >= SleepyAfter ? CharacterMood.Sleepy : CharacterMood.Idle;
    }

    /// <summary>[S-10203] Whether the moves over it turned back and forth often enough, lately enough, to be a pat.</summary>
    private bool Stroked(double x, DateTimeOffset now)
    {
        if (_lastX is { } last && Math.Abs(x - last) >= 1)
        {
            var direction = Math.Sign(x - last);
            if (_direction != 0 && direction != _direction)
            {
                _turns.Add(now);
            }

            _direction = direction;
        }

        _lastX = x;
        _turns.RemoveAll(t => now - t > StrokeWindow);
        if (_turns.Count >= StrokeTurns)
        {
            _turns.Clear();
            return true;
        }

        return false;
    }
}

/// <summary>[S-10204] The face's shapes and the gaze, as path data in the design's 100 by 100 box (<see cref="CharacterDesign"/>).</summary>
public static class CharacterFace
{
    /// <summary>
    /// [S-10204] Where the pupils look for a pointer at (<paramref name="dx"/>, <paramref name="dy"/>) from the eyes, in DIPs:
    /// toward it, all the way at <paramref name="reach"/> DIPs and beyond, less when it is closer, straight ahead on them.
    /// </summary>
    public static CharacterGaze Gaze(double dx, double dy, double reach)
    {
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length < 1e-6 || reach <= 0)
        {
            return new(0, 0);
        }

        var pull = Math.Min(1, length / reach);
        return new(dx / length * pull, dy / length * pull);
    }

    /// <summary>The weight of the face's lines (shut eyes, the mouth, a Z), from the eye's width: drawn in the same ink.</summary>
    public static double Ink(double eyeWidth) => eyeWidth * 0.26;

    /// <summary>How much heavier an exclamation's line is than the face's.</summary>
    public const double BangWeight = 1.15;

    /// <summary>Whether the mood shows the eyes open (round, looking); else drawn as a line (<see cref="ShutEye"/>).</summary>
    public static bool EyesOpen(CharacterMood mood) => mood is CharacterMood.Idle or CharacterMood.Curious or CharacterMood.Startled or CharacterMood.Sleepy;

    /// <summary>How tall the open eyes stand, of their full height: wide when curious or startled, half shut when sleepy.</summary>
    public static double EyeOpening(CharacterMood mood) => mood switch
    {
        CharacterMood.Curious => 1.12,
        CharacterMood.Startled => 1.25,
        CharacterMood.Sleepy => 0.45,
        _ => 1,
    };

    /// <summary>[S-10204] A shut eye at (<paramref name="x"/>, <paramref name="y"/>), <paramref name="width"/> wide: a happy arc (^) or a sleeping one (‿).</summary>
    public static string ShutEye(double x, double y, double width, CharacterMood mood)
    {
        var half = width / 2;
        var lift = width * 0.45;
        return mood is CharacterMood.Happy or CharacterMood.Excited
            ? $"M {N(x - half)},{N(y + (lift / 3))} Q {N(x)},{N(y - lift)} {N(x + half)},{N(y + (lift / 3))}"
            : $"M {N(x - half)},{N(y)} Q {N(x)},{N(y + (lift / 2))} {N(x + half)},{N(y)}";
    }

    /// <summary>
    /// [S-10204] The mouth at (<paramref name="x"/>, <paramref name="y"/>), <paramref name="width"/> wide, for a mood: a small
    /// smile, a grin, an open laugh, a round "o", a flat line; <paramref name="filled"/> says whether it is drawn filled.
    /// </summary>
    public static string Mouth(double x, double y, double width, CharacterMood mood, out bool filled)
    {
        var half = width / 2;
        filled = mood is CharacterMood.Excited or CharacterMood.Curious or CharacterMood.Startled or CharacterMood.Asleep;
        return mood switch
        {
            CharacterMood.Happy => $"M {N(x - half)},{N(y - 1)} Q {N(x)},{N(y + (width * 0.6))} {N(x + half)},{N(y - 1)}",
            CharacterMood.Excited => $"M {N(x - half)},{N(y - 1)} Q {N(x)},{N(y + (width * 0.9))} {N(x + half)},{N(y - 1)} Z",
            CharacterMood.Curious or CharacterMood.Asleep => Round(x, y + 1, width * 0.18, width * 0.2),
            CharacterMood.Startled => Round(x, y + 2, width * 0.24, width * 0.3),
            CharacterMood.Sleepy => $"M {N(x - (half * 0.6))},{N(y + 1)} L {N(x + (half * 0.6))},{N(y + 1)}",
            _ => $"M {N(x - (half * 0.7))},{N(y)} Q {N(x)},{N(y + (width * 0.35))} {N(x + (half * 0.7))},{N(y)}",
        };
    }

    /// <summary>How much the cheeks glow: lit when happy or excited, faint otherwise.</summary>
    public static double Blush(CharacterMood mood) => mood is CharacterMood.Happy or CharacterMood.Excited ? 0.85 : mood == CharacterMood.Asleep ? 0.5 : 0.3;

    /// <summary>An ellipse as path data.</summary>
    public static string Round(double x, double y, double rx, double ry)
        => $"M {N(x - rx)},{N(y)} A {N(rx)},{N(ry)} 0 1 0 {N(x + rx)},{N(y)} A {N(rx)},{N(ry)} 0 1 0 {N(x - rx)},{N(y)} Z";

    /// <summary>A box at (<paramref name="x"/>, <paramref name="y"/>), <paramref name="w"/> by <paramref name="h"/>, its corners <paramref name="r"/> round, as path data.</summary>
    public static string RoundedBox(double x, double y, double w, double h, double r)
    {
        r = Math.Min(r, Math.Min(w, h) / 2);
        return $"M {N(x + r)},{N(y)} L {N(x + w - r)},{N(y)} A {N(r)},{N(r)} 0 0 1 {N(x + w)},{N(y + r)} L {N(x + w)},{N(y + h - r)} "
            + $"A {N(r)},{N(r)} 0 0 1 {N(x + w - r)},{N(y + h)} L {N(x + r)},{N(y + h)} A {N(r)},{N(r)} 0 0 1 {N(x)},{N(y + h - r)} "
            + $"L {N(x)},{N(y + r)} A {N(r)},{N(r)} 0 0 1 {N(x + r)},{N(y)} Z";
    }

    /// <summary>A heart, <paramref name="size"/> across, its middle at (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public static string Heart(double x, double y, double size)
    {
        var s = size / 2;
        return $"M {N(x)},{N(y + s)} C {N(x - (s * 2))},{N(y - (s * 0.2))} {N(x - (s * 0.9))},{N(y - (s * 1.5))} {N(x)},{N(y - (s * 0.45))} "
            + $"C {N(x + (s * 0.9))},{N(y - (s * 1.5))} {N(x + (s * 2))},{N(y - (s * 0.2))} {N(x)},{N(y + s)} Z";
    }

    /// <summary>A number as path data writes it (invariant, two decimals at most).</summary>
    public static string N(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);
}
