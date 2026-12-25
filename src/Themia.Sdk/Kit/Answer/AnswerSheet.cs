namespace Themia.Sdk.Kit;

/// <summary>
/// [S-21180] What a card with no room for its list says of its one subject (today's weather), or that nothing is held: a kind fills it from its
/// data (pure, tested) and <see cref="AnswerPlan"/> says which of it stands where in a box. Wordings run longest first.
/// </summary>
public sealed record AnswerSheet
{
    /// <summary>What it is about ("Today").</summary>
    public required IReadOnlyList<AnswerText> Name { get; init; }

    /// <summary>The reading ("13° / 6°", then "13°").</summary>
    public required IReadOnlyList<AnswerText> Reading { get; init; }

    /// <summary>The sentence, its last wording the last resort.</summary>
    public required IReadOnlyList<AnswerText> Answer { get; init; }

    /// <summary>The line under the sentence.</summary>
    public required IReadOnlyList<AnswerText> Line { get; init; }

    /// <summary>The kind has a picture (the sky).</summary>
    public bool Picture { get; init; }

    /// <summary>[S-21186] The reading is old: "From 8:12 AM"; null: it is not.</summary>
    public string? Stale { get; init; }

    /// <summary>[S-21187] Nothing is held: the reading is why, quiet, and a wide card has no figure.</summary>
    public bool Empty { get; private init; }

    /// <summary>
    /// [S-21187] Nothing is held yet: what the card is about (<paramref name="name"/>, longest first) over why (<paramref name="why"/>, longest
    /// first); "--" where no reason fits.
    /// </summary>
    public static AnswerSheet Nothing(IReadOnlyList<AnswerText> name, IReadOnlyList<AnswerText> why)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(why);
        return new AnswerSheet { Name = name, Reading = [.. why, None], Answer = name, Line = why, Empty = true };
    }

    /// <summary>What stands for a reading there is none of.</summary>
    public static AnswerText None { get; } = "--";
}
