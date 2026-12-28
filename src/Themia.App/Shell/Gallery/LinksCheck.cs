#if DEBUG
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Localization;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Sdk.Samples;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24557] Debug only: <c>Themia.exe --check links &lt;outDir&gt;</c>. A real host over two stand-in displays off-screen, a view of days on the one and a
/// view of days, apps, people and drives on the other, every card on its sample. The pointer is put on a part by where it is: what XAML's hit test finds
/// at the part's centre, outermost first, hears it come and go (<see cref="LinkProbe"/>; XAML takes no pointer of its own without a real one). For each
/// thing pointed at: which cards answer (parts that step back, or the card's mark), that the others keep every pixel's strength, that nothing moves, and
/// that all is back once the pointer left, a menu opened, edit mode began or the view was switched. Then what one change costs.
/// </summary>
internal static class LinksCheck
{
    private const string Scope = "links-check";
    private const string LeftId = "links-check-left";
    private const string RightId = "links-check-right";
    private const double Gap = 24;

    /// <summary>A kind, the config it stands with, and the preview state that has what is pointed at (null: its sample).</summary>
    private sealed record Placed(string Kind, string Config = "{}", string? State = null);

    private static readonly Placed[] Left =
    [
        new("calendar"), new("calendarWeek"), new("weatherForecast"), new("screenTime"), new("habitHistory"), new("tasks", State: "every"),
        new("habitTracker", """{ "style": "Week" }"""), new("date"), new("countdown"), new("meeting"), new("weatherNow"), new("clock"), new("calendarDay"),
    ];

    // Not the notifications: they are this PC's, and the pictures are kept.
    private static readonly Placed[] Right =
    [
        new("calendarAgenda"), new("calendarStrip"), new("calendarYear"), new("screenTimeApps", """{ "style": "List" }"""), new("mixer"), new("email"),
        new("contacts"), new("drives"), new("drive"), new("disk"), new("sun"), new("airQuality"),
    ];

    /// <summary>The kinds with readings of this PC, which move by themselves.</summary>
    private static readonly string[] Live = ["drives", "drive", "disk", "clock"];

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "links",
        "<outDir>",
        """
        what is pointed at in one widget is seen lightly in the others: a day, an event, an app, a person and a drive pointed at by hit test on two
        stand-in displays with a view each, the cards that answer, the rest untouched, nothing moved, all of it back when the pointer leaves, a menu
        opens, edit mode begins or the view changes; what one change costs; PASS or FAIL and a picture of each [S-24557]
        """,
        run => RunAsync(run.PathArg(0)));

    private static async Task<int> RunAsync(string outDir)
    {
        var report = new CheckReport(Scope, Path.Combine(outDir, "links.txt"));
        try
        {
            Directory.CreateDirectory(outDir);
            using var pointer = new Pointer();
            using var desk = await StartAsync().ConfigureAwait(true);
            await new Run(report, outDir, desk, pointer).AllAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static async Task<StandInDesktop> StartAsync()
    {
        var state = AppState.CreateDefault();
        var days = state.Views[0];
        var things = ViewState.Create("things");
        state.Views.Clear();
        state.Views.AddRange([days, things]);
        days.RemoveAll(_ => true);
        state.ShowViewOn(LeftId, days.Id);
        state.ShowViewOn(RightId, things.Id);

        var desk = StandInDesktop.Create(Scope, state);
        try
        {
            desk.UseCheckButton(static () => false);
            var left = desk.Add(StandInDesktop.Display(LeftId, StandInDesktop.OffScreen(3000, 2000)));
            var right = desk.Add(StandInDesktop.Display(RightId, StandInDesktop.OffScreen(3000, 2000, left: 3000)));
            desk.Show();
            await desk.ReadyAsync("the displays", looks: false).ConfigureAwait(true);
            desk.Host.Mutate(
                s =>
                {
                    Lay(s.Views[0], Left, left.Metrics);
                    Lay(s.Views[1], Right, right.Metrics);
                },
                undo: null);
            await desk.ReadyAsync("the cards", looks: false).ConfigureAwait(true);
            foreach (var card in Cards(desk))
            {
                if (card.ShowsSetup)
                {
                    card.RunForPreview(standIn: true);
                }

                if (Left.Concat(Right).First(p => p.Kind == card.Model.Kind.Value).State is { } shows)
                {
                    await ((IWidgetPreviewState)card.View!).ShowPreviewStateAsync(shows).ConfigureAwait(true);
                }
                else if (card.View is IWidgetSample sample)
                {
                    await sample.ShowSampleAsync().ConfigureAwait(true);
                }
            }

            await desk.ReadyAsync("the samples", looks: false).ConfigureAwait(true);
            return desk;
        }
        catch
        {
            desk.Dispose();
            throw;
        }
    }

    /// <summary>The kinds at their natural size, in columns from the top left.</summary>
    private static void Lay(ViewState view, Placed[] kinds, ScreenMetrics screen)
    {
        double x = Gap, y = Gap, width = 0;
        foreach (var (kind, config, _) in kinds)
        {
            var natural = ModuleCatalog.Widgets.Single(d => d.Id.Value == kind).SizingOf().Natural;
            if (y + natural.Height + Gap > screen.Height - Gap)
            {
                (x, y, width) = (x + width + Gap, Gap, 0);
            }

            var widget = WidgetInstance.Create(new WidgetId(kind), new FracRect(x / screen.Width, y / screen.Height, natural.Width / screen.Width, natural.Height / screen.Height));
            widget.Config = StateJson.Merged(widget.Config, config);
            ScratchViews.Place(view, widget);
            y += natural.Height + Gap;
            width = Math.Max(width, natural.Width);
        }
    }

    private static IEnumerable<WidgetCard> Cards(StandInDesktop desk) => desk.Surfaces.SelectMany(s => Walk(s.DebugRoot).OfType<WidgetCard>());

    private static IEnumerable<UIElement> Walk(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is UIElement { Visibility: Visibility.Visible } element)
            {
                yield return element;
                foreach (var inner in Walk(child))
                {
                    yield return inner;
                }
            }
        }
    }

    /// <summary>The check's pointer: the parts that take one, and those it is on.</summary>
    private sealed class Pointer : IDisposable
    {
        private readonly Dictionary<UIElement, (Action Enter, Action Leave)> _parts = [];
        private List<UIElement> _on = [];
        private (UIElement Root, Point At)? _at;

        public Pointer()
        {
            LinkProbe.Wired = (part, enter, leave) => _parts[part] = (enter, leave);
            LinkProbe.Unwired = part =>
            {
                _parts.Remove(part);
                if (_on.Remove(part))
                {
                    // Drawn again under a resting pointer: XAML asks once more what is there, after the layout.
                    part.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
                    {
                        if (_at is { } at)
                        {
                            Stand(Hit(at.Root, at.At));
                        }
                    });
                }
            };
        }

        public void Dispose() => (LinkProbe.Wired, LinkProbe.Unwired) = (null, null);

        public IEnumerable<FrameworkElement> PartsOf(WidgetCard card) => Walk(card).OfType<FrameworkElement>().Where(_parts.ContainsKey);

        /// <summary>Move onto the middle of <paramref name="part"/>; false when something else takes the pointer there.</summary>
        public bool To(FrameworkElement part)
        {
            if (part.ActualWidth < 1 || part.ActualHeight < 1 || part.XamlRoot is null)
            {
                return false;
            }

            var at = part.TransformToVisual(null).TransformPoint(new Point(part.ActualWidth / 2, part.ActualHeight / 2));
            var chain = Hit(part.XamlRoot.Content, at);
            if (!chain.Contains(part))
            {
                return false;
            }

            _at = (part.XamlRoot.Content, at);
            Stand(chain);
            return true;
        }

        public void Away()
        {
            _at = null;
            Stand([]);
        }

        /// <summary>The parts under a point, the outermost first.</summary>
        private List<UIElement> Hit(UIElement root, Point at)
        {
            UIElement? top = null;
            foreach (var hit in VisualTreeHelper.FindElementsInHostCoordinates(at, root))
            {
                top = hit;
                break;
            }

            var chain = new List<UIElement>();
            for (DependencyObject? node = top; node is not null; node = VisualTreeHelper.GetParent(node))
            {
                if (node is UIElement element && _parts.ContainsKey(element))
                {
                    chain.Insert(0, element);
                }
            }

            return chain;
        }

        private void Stand(List<UIElement> chain)
        {
            var before = _on;
            _on = chain;
            foreach (var gone in Enumerable.Reverse(before).Except(chain).ToList())
            {
                _parts[gone].Leave();
            }

            foreach (var met in chain.Except(before).ToList())
            {
                _parts[met].Enter();
            }
        }
    }

    private sealed class Run(CheckReport report, string outDir, StandInDesktop desk, Pointer pointer)
    {
        /// <summary>Longer than the board's rest and the fade.</summary>
        private static readonly TimeSpan Seen = LinkBoard.Rest + TimeSpan.FromMilliseconds(400);

        private static LinkBoard Board => AppServices.Links!;

        private static readonly DateOnly Today = SampleDay.Today;

        public async Task AllAsync()
        {
            report.Say($"links-check: {Cards(desk).Count()} widgets on two displays, a view each");
            await SeenAsync().ConfigureAwait(true);

            // A card drawn again under the pointer lets go of what is pointed at: on a busy PC the samples are laid out only now.
            await desk.ReadyAsync("the samples at rest", looks: false).ConfigureAwait(true);
            Expect(Changed(), [], "nothing pointed at");

            await PointedAsync("today", "calendar", LinkTopics.HoveredDate, new DateLink(Today),
                ["calendarWeek", "calendarStrip", "calendarYear", "weatherForecast", "screenTime", "habitHistory", "tasks", "habitTracker"],
                ["date", "meeting", "weatherNow", "sun", "clock", "mixer", "drives", "drive", "disk", "contacts", "email", "countdown", "airQuality"]).ConfigureAwait(true);
            await PointedAsync("yesterday", "screenTime", LinkTopics.HoveredDate, new DateLink(Today.AddDays(-1)), ["calendar", "calendarYear", "habitHistory", "habitTracker"],
                ["date", "weatherNow", "clock", "mixer"]).ConfigureAwait(true);
            // The strip is this week: on the week's last day tomorrow is not on it.
            var start = RegionFormat.Current.WeekStart;
            string[] strip = CalendarDays.StartOfWeek(Today, start) == CalendarDays.StartOfWeek(Today.AddDays(1), start) ? ["calendarStrip"] : [];
            await PointedAsync("tomorrow", "weatherForecast", LinkTopics.HoveredDate, new DateLink(Today.AddDays(1)), ["calendar", "tasks", .. strip],
                ["date", "weatherNow", "clock", "mixer"]).ConfigureAwait(true);
            await PointedAsync("event", "calendarAgenda", LinkTopics.HoveredEvent, null, ["calendar", "calendarWeek"], ["clock", "mixer", "drives"]).ConfigureAwait(true);
            await PointedAsync("task", "tasks", LinkTopics.HoveredDate, new DateLink(Today), ["calendar", "weatherForecast"], ["clock", "mixer", "calendarAgenda"]).ConfigureAwait(true);
            await PointedAsync("app", "mixer", LinkTopics.HoveredApp, new AppLink("spotify"), ["screenTimeApps"], ["calendar", "clock", "weatherForecast", "drives"]).ConfigureAwait(true);
            await PointedAsync("person", "contacts", LinkTopics.HoveredPerson, new PersonLink("ana.silva@lumen.example"), ["email"], ["meeting", "clock", "mixer", "drives"]).ConfigureAwait(true);
            await PointedAsync("drive", "drives", LinkTopics.HoveredDrive, new DriveLink("C:"), [], ["drive", "disk", "clock", "mixer", "calendar"]).ConfigureAwait(true);

            await CrossedAsync().ConfigureAwait(true);
            await CostAsync().ConfigureAwait(true);
            await LetGoAsync().ConfigureAwait(true);
            await PickedAsync().ConfigureAwait(true);
        }

        private WidgetCard Card(string kind) => Cards(desk).First(c => c.Model.Kind.Value == kind);

        /// <summary>The cards that show something is pointed at elsewhere: a part stepped back.</summary>
        private List<string> Changed()
            => [.. Cards(desk).Where(c => Walk(c).Any(LinkShade.IsBack)).Select(c => c.Model.Kind.Value).Distinct().Order(StringComparer.Ordinal)];

        private void Expect(List<string> found, string[] wanted, string when)
            => report.Expect(found.SequenceEqual(wanted.Order(StringComparer.Ordinal)), $"{when}: {(found.Count == 0 ? "no card" : string.Join(", ", found))} changed");

        private static Task SeenAsync() => Task.Delay(Seen);

        /// <summary>
        /// The calendars draw themselves anew as the minute turns (their line of now), which takes the part under the pointer away and is no answer
        /// to it: a step that would run over the turn begins after it.
        /// </summary>
        private static async Task ClearOfTheMinuteAsync()
        {
            if (DateTimeOffset.Now is { Second: >= 53 } now)
            {
                await Task.Delay(TimeSpan.FromSeconds(62 - now.Second)).ConfigureAwait(true);
            }
        }

        /// <summary>Where every element of every card stands.</summary>
        private List<(string Kind, UIElement Element, System.Numerics.Vector3 At, System.Numerics.Vector2 Size)> Places()
            => [.. Cards(desk).Where(c => !Live.Contains(c.Model.Kind.Value)).SelectMany(c => Walk(c).Select(e => (c.Model.Kind.Value, e, e.ActualOffset, e.ActualSize)))];

        /// <summary>The pointer on the part of <paramref name="kind"/> that is <paramref name="value"/> (null: the first that is any of the topic).</summary>
        private bool PointAt<T>(string kind, LinkTopic<T> topic, T? value)
            where T : class, IEquatable<T>
        {
            foreach (var part in pointer.PartsOf(Card(kind)).ToList())
            {
                if (pointer.To(part) && Board.Peek(topic) is { } held && (value is null || held.Equals(value)))
                {
                    return true;
                }
            }

            pointer.Away();
            return false;
        }

        private async Task PointedAsync<T>(string name, string kind, LinkTopic<T> topic, T? value, string[] answer, string[] quiet)
            where T : class, IEquatable<T>
        {
            await ClearOfTheMinuteAsync().ConfigureAwait(true);
            var before = Places();
            if (!PointAt(kind, topic, value))
            {
                report.Fail($"{name}: the pointer found no such part in {kind}");
                return;
            }

            await SeenAsync().ConfigureAwait(true);
            var changed = Changed();
            report.Say($"{name}, pointed at in {kind} ({Board.Peek(topic)}): {string.Join(", ", changed)}");
            foreach (var card in answer)
            {
                report.Expect(changed.Contains(card), $"{name}: {card} shows it");
            }

            report.Expect(!changed.Intersect(quiet).Any(), $"{name}: {string.Join(", ", quiet)} stay as they are");
            report.Expect(!changed.Contains(kind), $"{name}: {kind}, under the pointer, dims nothing of its own");
            // [S-3310] The screen time over the days shows the app pointed at, its own bars: a filter it has had, no mark.
            var moved = before.Where(p => (topic.Id != LinkTopicId.HoveredApp || p.Kind != "screenTime") && (p.Element.ActualOffset != p.At || p.Element.ActualSize != p.Size)).ToList();
            report.Expect(moved.Count == 0, $"{name}: nothing moved ({moved.Count} parts of {before.Count}{string.Concat(moved.Take(4).Select(m => $"; {m.Kind} {m.Element.GetType().Name} {m.At} {m.Size} to {m.Element.ActualOffset} {m.Element.ActualSize}"))})");
            await PictureAsync(name).ConfigureAwait(true);

            pointer.Away();
            await SeenAsync().ConfigureAwait(true);
            Expect(Changed(), [], $"{name}, the pointer gone");
        }

        private async Task PictureAsync(string name)
        {
            foreach (var surface in desk.Surfaces)
            {
                await RenderHarness.SaveAsync(surface.DebugRoot, Path.Combine(outDir, $"links-{name}-{(surface.Monitor.Id == LeftId ? "left" : "right")}.png"), Scope).ConfigureAwait(true);
            }
        }

        /// <summary>[S-24535] The pointer runs over a month without resting.</summary>
        private async Task CrossedAsync()
        {
            var told = 0;
            using var ear = Board.Join();
            ear.Watch(LinkTopics.HoveredDate, () => told++);
            var crossed = pointer.PartsOf(Card("calendar")).ToList().Count(pointer.To);
            pointer.Away();
            await SeenAsync().ConfigureAwait(true);
            report.Expect(crossed > 20 && told == 0, $"the pointer across {crossed} parts of the month without resting: the others heard {told} changes");
        }

        /// <summary>[S-3302] [S-24550] A picked day stays when a view is switched and goes when it is let go.</summary>
        private async Task PickedAsync()
        {
            var day = new DateLink(Today.AddDays(1));
            using (var hand = Board.Join())
            {
                hand.Toggle(LinkTopics.SelectedDate, day);
            }

            await SeenAsync().ConfigureAwait(true);
            Expect(Changed(), [], "a day picked: the calendars show it, nothing is highlighted");
            await PictureAsync("picked").ConfigureAwait(true);
            var state = desk.Host.State;
            desk.Host.ShowView(RightId, state.Views[0].Id);
            await desk.ReadyAsync("the view switched", looks: false).ConfigureAwait(true);
            report.Expect(day.Equals(Board.Peek(LinkTopics.SelectedDate)), "a picked day stays when the view is switched");
            desk.Host.ShowView(RightId, state.Views[1].Id);
            await desk.ReadyAsync("the view back", looks: false).ConfigureAwait(true);
            using (var hand = Board.Join())
            {
                hand.Toggle(LinkTopics.SelectedDate, day);
            }

            await SeenAsync().ConfigureAwait(true);
            Expect(Changed(), [], "the day let go");
        }

        /// <summary>[S-24536] [S-11908] A menu, edit mode and a view switch take the hover.</summary>
        private async Task LetGoAsync()
        {
            (string What, string From, Action Go, Action Back)[] ends =
            [
                ("a menu opens", "calendar", static () => ItemMenu.Opened?.Invoke(), static () => { }),
                ("edit mode begins", "calendar", () => desk.Host.SetEditMode(true), () => desk.Host.SetEditMode(false)),
                ("its view is switched away", "calendarYear", () => desk.Host.ShowView(RightId, desk.Host.State.Views[0].Id), () => desk.Host.ShowView(RightId, desk.Host.State.Views[1].Id)),
            ];
            foreach (var (what, from, go, back) in ends)
            {
                await ClearOfTheMinuteAsync().ConfigureAwait(true);
                var pointed = PointAt(from, LinkTopics.HoveredDate, new DateLink(Today));
                await SeenAsync().ConfigureAwait(true);
                var lit = Changed().Count;
                go();
                await SeenAsync().ConfigureAwait(true);
                report.Expect(pointed && lit > 0, $"{what}: {lit} kinds showed the day before");
                Expect(Changed(), [], what);
                pointer.Away();
                back();
                await desk.ReadyAsync(what, looks: false).ConfigureAwait(true);
            }
        }

        /// <summary>What the day under the pointer changing costs the UI thread, the other widgets told each time.</summary>
        private async Task CostAsync()
        {
            var days = pointer.PartsOf(Card("calendar")).ToList();
            var (watch, changes, worst) = (new Stopwatch(), 0, TimeSpan.Zero);
            for (var round = 0; round < 4; round++)
            {
                foreach (var day in days)
                {
                    var from = watch.Elapsed;
                    watch.Start();
                    var met = pointer.To(day);
                    Board.Settle();
                    foreach (var surface in desk.Surfaces)
                    {
                        surface.DebugRoot.UpdateLayout();
                    }

                    watch.Stop();
                    changes += met ? 1 : 0;
                    worst = watch.Elapsed - from is var took && took > worst && round > 0 ? took : worst;
                    await RenderSettle.FramesAsync(1).ConfigureAwait(true);
                }
            }

            pointer.Away();
            await SeenAsync().ConfigureAwait(true);
            report.Say($"one change of the day pointed at, {Cards(desk).Count()} widgets shown: {watch.Elapsed.TotalMilliseconds / Math.Max(1, changes):0.00} ms on average over {changes}, {worst.TotalMilliseconds:0.0} ms at most");
        }
    }
}
#endif
