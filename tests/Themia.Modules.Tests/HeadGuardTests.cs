using Xunit;

namespace Themia.Tests;

/// <summary>
/// [S-18801] A kind with a head stands its message in the body under it. The message base lifts itself onto a card's top edge;
/// under a head that edge is the head's band, so a state panel left where it is draws its glyph and sentence over the head's
/// line (the task list's "Nothing open" stood 12 DIP up in its head, found by the widget audit of 2026-12-17).
/// </summary>
public partial class HeadGuardTests
{
    [Fact]
    public void S18801_a_kind_with_a_head_stands_its_message_under_it()
    {
        var wrong = new List<string>();
        foreach (var module in RepoFiles.WidgetModules())
        {
            var sources = RepoFiles.CSharp(module).Select(File.ReadAllText).ToList();
            var headed = sources.Any(Headed) || sources.Any(SharedFrame().IsMatch);
            var states = sources.Any(s => s.Contains("KitStatePanel", StringComparison.Ordinal) || s.Contains("KitBinding", StringComparison.Ordinal));
            if (headed && states && !sources.Any(s => s.Contains(".Message(", StringComparison.Ordinal) || s.Contains("HeadView.Under(", StringComparison.Ordinal)))
            {
                wrong.Add(Path.GetFileName(module));
            }
        }

        // The answers' view holds the frame for its kinds, and places their message itself.
        Assert.Contains("_frame.Message(_message);", File.ReadAllText(RepoFiles.Source("AnswerView.cs")), StringComparison.Ordinal);

        Assert.True(wrong.Count == 0, "a head and a message, but the message is not placed with HeadFrame.Message or HeadView.Under: " + string.Join(", ", wrong));
    }

    [Fact]
    public void S21188_a_frame_on_the_cards_top_edge_is_in_a_view_that_says_it_owns_it()
    {
        // Said by the frame alone the card still adds its inset over it: a message without a bar over it hung half of that too low.
        var owners = RepoFiles.CSharp(RepoFiles.SdkWinUI).Concat(RepoFiles.WidgetModules().SelectMany(RepoFiles.CSharp))
            .Select(f => (File: f, Source: File.ReadAllText(f)))
            .Where(f => f.Source.Contains("new(ownsTopEdge: true", StringComparison.Ordinal) || f.Source.Contains("new HeadFrame(ownsTopEdge: true", StringComparison.Ordinal))
            .ToList();

        Assert.Contains(owners, o => Path.GetFileName(o.File) == "AnswerView.cs");
        Assert.All(owners, o => Assert.True(SaysItOwnsItsTop(o.Source), RepoFiles.Relative(o.File)));

        // A message in no panel does not take back a lift it never had: that put it as much too low, with a bar and without.
        Assert.Contains("lifted: state is not Message.MessageView", File.ReadAllText(RepoFiles.Source("HeadView.cs")), StringComparison.Ordinal);
    }

    [Fact]
    public void S21610_the_frame_tells_the_small_face_what_the_card_stands_on()
    {
        // Told by the frame, on every change and to a face handed over after it; a kind that had to do it itself forgot it.
        Assert.Contains("(_small as IWidgetGroundAware)?.ApplyGround(value);", File.ReadAllText(RepoFiles.Source("HeadFrame.cs")), StringComparison.Ordinal);
        Assert.Contains("(face as IWidgetGroundAware)?.ApplyGround(_ground);", File.ReadAllText(RepoFiles.Source("HeadFrame.Forms.cs")), StringComparison.Ordinal);
    }

    /// <summary>Whether a view says the card's top edge is its own: in its source, or in that of the kit's view it is made of (the words' <c>WordsView</c>).</summary>
    private static bool SaysItOwnsItsTop(string source)
        => (source.Contains("IWidgetTopEdge", StringComparison.Ordinal) && source.Contains("bool OwnsTopEdge => true;", StringComparison.Ordinal))
            || (ViewBase().Match(source) is { Success: true } made
                && RepoFiles.CSharp(RepoFiles.SdkWinUI).Where(f => Path.GetFileName(f) == made.Groups["base"].Value + ".cs").Any(f => SaysItOwnsItsTop(File.ReadAllText(f))));

    [System.Text.RegularExpressions.GeneratedRegex(@"\bclass \w+View(\([^)]*\))? : (?<base>\w+View)\b")]
    private static partial System.Text.RegularExpressions.Regex ViewBase();

    /// <summary>Whether a source holds a head of its own: its frame.</summary>
    private static bool Headed(string source) => HeadField().IsMatch(source);

    [System.Text.RegularExpressions.GeneratedRegex(@"\bHeadFrame\s+_\w+\s*(=|;)")]
    private static partial System.Text.RegularExpressions.Regex HeadField();

    /// <summary>A kind on a frame of the SDK's that holds the head for it and leaves a message to the kind: the timers', the meters'.</summary>
    [System.Text.RegularExpressions.GeneratedRegex(@"\b(TimeFrameView|MeterFrame)\s+_?\w+\s*(=|;)|\bnew (TimeFrameView|MeterFrame)\b|:\s*MeterFrameView\b")]
    private static partial System.Text.RegularExpressions.Regex SharedFrame();

    /// <summary>A kind that is one answer: its view is the answers', head, message and all.</summary>
    [System.Text.RegularExpressions.GeneratedRegex(@"\bclass\s+\w+\s*(\([^)]*\))?\s*:\s*AnswerView\b")]
    private static partial System.Text.RegularExpressions.Regex Answers();

    [Fact]
    public void S20290_no_kind_places_a_head_itself()
    {
        // The one place that lays head and body is HeadFrame: a kind that made a HeadView of its own would keep it on top.
        var wrong = RepoFiles.WidgetModules()
            .Where(m => RepoFiles.CSharp(m).Select(File.ReadAllText).Any(s => s.Contains("new HeadView(", StringComparison.Ordinal) || OwnHead().IsMatch(s)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(wrong.Count == 0, "a head of its own beside HeadFrame: " + string.Join(", ", wrong));
    }

    [Fact]
    public void S23800_the_one_frame_hands_every_kinds_icon_to_its_title_bar()
        => Assert.Contains("Head.Icon = config.Icon;", File.ReadAllText(RepoFiles.Source("HeadFrame.cs")), StringComparison.Ordinal);

    [Fact]
    public void S23802_who_measures_the_bars_title_counts_its_icon()
    {
        // A line that asks how wide the title is, to say more or less beside it, would run into the icon's room.
        var measured = RepoFiles.CSharp(RepoFiles.SdkWinUI).Concat(RepoFiles.WidgetModules().SelectMany(RepoFiles.CSharp))
            .SelectMany(f => File.ReadLines(f).Select(line => (File: RepoFiles.Relative(f), Line: line)))
            .Where(l => MeasuresTitle().IsMatch(l.Line))
            .ToList();
        Assert.True(measured.Count >= 5, "the guard finds the kinds that measure their title");
        Assert.All(measured, l => Assert.True(l.Line.Contains("HeadForms.IconRoom(", StringComparison.Ordinal), $"{l.File}: {l.Line.Trim()}"));
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"\bWide\(\s*(_frame\.)?Head\.Title\b")]
    private static partial System.Text.RegularExpressions.Regex MeasuresTitle();

    [Fact]
    public void S20295_a_list_without_a_search_says_so_in_one_line()
    {
        // A view with its parts (BluetoothView.*.cs): a module may hold a list that searches beside a card that does not.
        var quiet = RepoFiles.WidgetModules()
            .SelectMany(m => RepoFiles.CSharp(m).GroupBy(f => Path.GetFileName(f).Split('.')[0], f => File.ReadAllText(f), (name, texts) => (Name: name, Texts: texts.ToList())))
            .Where(v => v.Texts.Any(s => s.Contains("Head.Searchable = false", StringComparison.Ordinal)))
            .ToList();
        Assert.Contains(quiet, v => v.Name.StartsWith("Bluetooth", StringComparison.Ordinal));

        // It listens to no search then: a handler would never hear one.
        Assert.All(quiet, v => Assert.DoesNotContain(v.Texts, s => s.Contains("Head.Searched +=", StringComparison.Ordinal)));
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"\bHeadView\s+_\w+\s*(=|;)")]
    private static partial System.Text.RegularExpressions.Regex OwnHead();

    [Fact]
    public void S18801_the_guard_reads_the_kinds_that_have_a_head()
    {
        // The rule above is only as good as what it finds: the kinds the head was built for are among the modules it reads.
        Holds("a frame of its own", Headed, "Bluetooth", "Calendar", "Clipboard", "Contacts", "DeviceBatteries", "Drives", "Email", "Fence", "Folder", "HabitTracker", "Meeting", "Mixer", "NetworkAdapters", "Notes", "Notifications", "Rss", "Scratchpad", "ScreenTimeApps", "Tasks", "TopProcesses");

        // And those whose head a shared view holds: a kind that leaves its frame for one of these moves down here, and out only when it has no head at all any more (the weather summary, [S-24910]).
        Holds("the timers' or the meters' frame", SharedFrame().IsMatch, "AirQuality", "Alarm", "Battery", "Countdown", "Drive", "FocusSession", "HabitHistory", "Moon", "Pomodoro", "RainNextHour", "ScreenTime", "Stopwatch", "Sun");
        Holds("the answers' view", Answers().IsMatch, "WeatherForecast");
    }

    private static void Holds(string what, Func<string, bool> found, params string[] kinds)
    {
        var read = RepoFiles.WidgetModules()
            .Where(m => RepoFiles.CSharp(m).Select(File.ReadAllText).Any(found))
            .Select(m => Path.GetFileName(m)!.Replace("Themia.Widget.", string.Empty, StringComparison.Ordinal));
        var lost = kinds.Except(read, StringComparer.Ordinal).ToList();
        Assert.True(lost.Count == 0, $"no longer read as standing on {what}: " + string.Join(", ", lost));
    }
}
