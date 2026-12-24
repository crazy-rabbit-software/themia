using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Bluetooth;

/// <summary>[S-21670] What one device says: read once from a pass, in words, before any size is known.</summary>
/// <param name="Name">Its name; the widget's own with no device to name.</param>
/// <param name="Type">What it is ("Keyboard"); empty where nothing is known of it.</param>
/// <param name="Glyph">Its kind's glyph.</param>
/// <param name="Percent">Its battery, 0..100; null where it reports none or is not connected.</param>
/// <param name="Why">Why there is nothing to read of it ("Not connected", "Bluetooth is turned off"); null while it is connected.</param>
/// <param name="Status">Its connection in a word, "Connected"; empty where the user leaves it out.</param>
/// <param name="Signal">Its signal's strength ("−52 dBm"), where that is asked for and read; else empty. Only a row of its own says it.</param>
public sealed record DeviceFacts(string Name, string Type, string Glyph, int? Percent, string? Why, string Status, string Signal = "")
{
    /// <summary>The other paired devices, in the order they are shown.</summary>
    public IReadOnlyList<DeviceFacts> Others { get; init; } = [];

    /// <summary>[S-21676] Its connection where its signal is weak, "Weak signal"; empty else, or where the signal is not asked for.</summary>
    public string Weak { get; init; } = string.Empty;

    /// <summary>[S-21670] <see cref="Why"/> said shorter and still true, the longest first ("Bluetooth is off", "Off"): a reason is never cut.</summary>
    public IReadOnlyList<string> Shorter { get; init; } = [];

    /// <summary>Every wording of why there is nothing to read, the longest first; none while it is connected.</summary>
    public IReadOnlyList<string> Whys => Why is { } why ? [why, .. Shorter] : [];

    /// <summary>[S-21675] The plate the whole card lies on where it has no ground of its own (root [S-20969]): a low figure never stands on a bare wallpaper. Null: none.</summary>
    public ColourRole? Plate => Low ? ColourRole.CriticalGround : null;

    /// <summary>The percentage as the app writes one ("46 %").</summary>
    public string Battery { get; init; } = string.Empty;

    /// <summary>The widest its percentage gets ("100 %"): what a form reserves, so none changes with a reading.</summary>
    public string Full { get; init; } = string.Empty;

    /// <summary>[S-3254] Its battery is low.</summary>
    public bool Low => DeviceRules.IsLowBattery(Percent);

    /// <summary>All of it in words, for a card that cuts its name and a reader who cannot see the glyph.</summary>
    public string Tooltip => string.Join(" · ", new[] { Name, Type, Why ?? Status, Battery, Weak }.Where(t => t.Length > 0));

    /// <summary>[S-21670] <paramref name="device"/> in words: a device that is not connected has no battery (Windows keeps the last one it saw).</summary>
    public static DeviceFacts Of(BluetoothDeviceEntry device, bool connection, bool signal, Locale locale)
    {
        var connected = BluetoothRules.ConnectionLabel(true, locale);
        var bars = signal && device.Connected ? BluetoothRules.SignalBars(device.SignalDbm) : null;
        return new DeviceFacts(
            device.Name.Length > 0 ? device.Name : BluetoothStr.WidgetsA_Bluetooth_UnknownDevice.Text(locale),
            BluetoothRules.TypeLabel(device.Kind, locale),
            DeviceItems.Glyph((DeviceKind)device.Kind),
            device is { Connected: true, BatteryPercent: >= 0 and <= 100 } ? device.BatteryPercent : null,
            device.Connected ? null : Strings.Get(locale, Str.Details_Disk_NotConnected),
            device.Connected && connection ? connected : string.Empty,
            bars is null ? string.Empty : BluetoothRules.SignalLabel(device.SignalDbm)!)
        {
            Shorter = device.Connected ? [] : Away(locale),
            Weak = bars <= 1 ? BluetoothStr.Bluetooth_Device_Weak.Text(locale) : string.Empty,
            Battery = device is { Connected: true, BatteryPercent: >= 0 and <= 100 and var percent } ? Formatting.Percent(locale, percent / 100.0) : string.Empty,
            Full = Formatting.Percent(locale, 1),
        };
    }

    /// <summary>
    /// [S-21670] The widget's device from a pass: the one its config names, else the first connected, with the other paired ones where it shows them.
    /// None to show (paired no more, the radio off): its name as it was chosen and why.
    /// </summary>
    public static DeviceFacts From(BluetoothSnapshot snapshot, BluetoothDeviceConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        var own = BluetoothStr.Bluetooth_Device_Label.Text(locale);
        DeviceFacts None(string name, string why, IReadOnlyList<string> shorter)
        {
            var known = name.Length > 0;
            var kind = (BluetoothDeviceKind)DeviceKinds.FromName(name);
            return new DeviceFacts(known ? name : own, known ? BluetoothRules.TypeLabel(kind, locale) : string.Empty, known ? DeviceItems.Glyph((DeviceKind)kind) : Glyphs.Bluetooth, null, why, string.Empty) { Shorter = shorter };
        }

        if (snapshot.Status != BluetoothStatus.Ok)
        {
            return None(config.DeviceName, BluetoothRules.StatusMessage(snapshot.Status, locale), BluetoothRules.StatusShorter(snapshot.Status, locale));
        }

        var shows = config.Shows;
        var paired = BluetoothRules.Arrange(snapshot.Devices, connectedOnly: false, locale);
        var device = BluetoothItems.Pick(paired, config.Device);
        var facts = device is { } found ? Of(found, shows.Connection, shows.Signal, locale)
            : config.Device.Length > 0 ? None(config.DeviceName, Strings.Get(locale, Str.Details_Disk_NotConnected), Away(locale))
            : None(string.Empty, BluetoothRules.StatusMessage(BluetoothStatus.Ok, locale), BluetoothRules.StatusShorter(BluetoothStatus.Ok, locale));
        return config.OtherDevices ? facts with { Others = Rest(paired, device?.Id, shows.Connection, locale) } : facts;
    }

    /// <summary>"Not connected" in a word.</summary>
    private static IReadOnlyList<string> Away(Locale locale) => [Strings.Get(locale, Str.Toggle_Off)];

    /// <summary>[S-21670] Every other device: the low ones first, then the connected by their battery, the emptiest first, then those that report none, last those not connected.</summary>
    private static IReadOnlyList<DeviceFacts> Rest(IReadOnlyList<BluetoothDeviceEntry> paired, string? shown, bool connection, Locale locale)
        => [.. paired.Where(d => d.Id != shown)
            .Select(d => Of(d, connection, signal: false, locale))
            .OrderBy(f => f.Why is not null ? 2 : f.Percent is null ? 1 : 0)
            .ThenBy(f => f.Percent ?? 0)];
}

/// <summary>[S-21671] What the face stands in: its body's box, the title bar over (or under) it and the ground.</summary>
/// <param name="Bar">The title bar's height; 0 without one, and the body names the device itself.</param>
public readonly record struct DeviceRoom(double Width, double Height, double Bar = 0, bool Bare = false);

/// <summary>
/// [S-21671] The one rule of the Bluetooth device's card: for its box, which parts of the device stand, where and on which step. One design; the box
/// alone chooses its form. Pure.
/// </summary>
public static class DeviceFace
{
    /// <summary>[S-21672] The body worth a title bar over it: with the bar's 30 the bar stands from 130 high.</summary>
    public static double BarWidth => CardForms.Of(100);

    /// <inheritdoc cref="BarWidth"/>
    public static double BarBody => CardForms.Of(100);

    /// <summary>The pane of the device itself beside the others, and the least a column of those is wide.</summary>
    private const double Pane = 280, Column = 220;

    private static double Caption => CardFace.Line(FamilyType.Caption);

    private static double Body => CardFace.Line(FamilyType.Body);

    /// <summary>The parts of <paramref name="facts"/> in <paramref name="room"/>, texts measured by <paramref name="wide"/>.</summary>
    public static IReadOnlyList<CardPart> Fit(DeviceFacts facts, DeviceRoom room, Func<string, TypeStep, double> wide)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var face = new CardFace(wide);
        var (width, height) = (room.Width, room.Height);
        var side = CardForms.Side(room.Bare);
        if (room.Bar <= 0 && height < CardForms.Head)
        {
            Line(face, facts, width, height, room.Bare);
        }
        else if (room.Bar <= 0 && (width < CardForms.Narrow || (facts.Percent is not null && width < CardForms.Of(130) && height < CardForms.Of(80))))
        {
            Stack(face, facts, width, height, side);
        }
        else if (room.Bar <= 0 && (height < CardForms.Of(80) || (height < CardForms.Of(100) && width >= CardForms.Of(160) && Beside(face, facts, width, side))))
        {
            Lead(face, facts, width, height, side);
        }
        else
        {
            Card(face, facts, room, side);
        }

        return face.Parts;
    }

    // ---- the device itself ------------------------------------------------------------------------------

    /// <summary>[S-21673] Under 60 high: one line, in Caption under 30. The percentage alone; then what it is before it; then its glyph, its name and its connection.</summary>
    private static void Line(CardFace face, DeviceFacts facts, double width, double height, bool bare)
    {
        var strip = height < CardForms.Row;
        var (step, strong) = strip ? (FamilyType.Caption, CardFace.CaptionStrong) : (FamilyType.Body, FamilyType.BodyStrong);
        var y = CardForms.Middle(height, CardFace.Line(step));
        var caption = CardForms.Middle(height, Caption);
        var wants = Glyph(facts);
        var glyph = CardForms.Middle(height, FamilyShape.Icon);

        // What stands at the end: the figure, or the state in a word.
        var figure = Figure(facts, strong, FamilyType.Regular(strong));
        if (width < CardForms.Of(80))
        {
            IReadOnlyList<CardRun> middle = figure.Count > 0 ? face.Wide(figure) <= width ? figure : face.Wide([Digits(figure)]) <= width ? [Digits(figure)] : []
                : width >= CardForms.Of(40) && Reason(face, facts, FamilyType.Caption, width - (2 * FamilySpace.S1)) is { } why ? [new CardRun(why, FamilyType.Caption, ColourRole.TextSecondary)] : [];
            if (middle.Count > 0)
            {
                face.Text(0, figure.Count > 0 ? y : caption, width, middle, CardAlign.Middle);
            }
            else
            {
                face.Add(new CardGlyph(new GraphBox(CardForms.Middle(width, FamilyShape.Icon), glyph, FamilyShape.Icon, FamilyShape.Icon), facts.Glyph, wants));
            }

            return;
        }

        var side = bare ? 0 : width < CardForms.Narrow ? FamilySpace.Inset / 2 : FamilySpace.Inset;
        var after = side + FamilyShape.Icon + FamilySpace.GlyphGap;
        var room = width - (2 * side);

        // The name in Caption where Body has no room for it beside the whole state.
        var full = figure.Count > 0 ? face.Wide(figure) : face.Wide(facts.Why ?? facts.Status, FamilyType.Caption);
        var named = after + face.Wide(facts.Name, step) + (full > 0 ? FamilySpace.ColumnGap + full : 0) + side <= width ? step : FamilyType.Caption;

        // The longest way to say the state that leaves the name its room.
        var name = face.Wide(facts.Name, named);
        var end = figure;
        if (figure.Count == 0)
        {
            IReadOnlyList<string> says = facts.Why is not null ? facts.Whys : [facts.Weak, facts.Status];
            foreach (var said in says.Where(s => s.Length > 0))
            {
                end = [new CardRun(said, FamilyType.Caption, ColourRole.TextSecondary)];
                if (after + name + FamilySpace.ColumnGap + face.Wide(end) + side <= width)
                {
                    break;
                }
            }

            // Why there is nothing to read is worth more than the glyph; its connection is not.
            if (facts.Why is not null && face.Wide(end) is var alone && alone > room - FamilyShape.Icon - FamilySpace.GlyphGap && alone <= room)
            {
                face.Text(side, caption, room, end);
                return;
            }

            end = end.Count > 0 && face.Wide(end) <= room - FamilyShape.Icon - FamilySpace.GlyphGap ? end : [];
        }

        var at = face.Wide(end);
        var left = at > 0 ? width - side - at - (named == step ? FamilySpace.ColumnGap : FamilySpace.S2) : width - side;
        if (at > 0)
        {
            face.Text(width - side - at, figure.Count > 0 ? y : caption, at, end, CardAlign.End);
        }

        if (left - after < Math.Min(name, CardForms.Of(60)))
        {
            // No room for its name: what it is, in a word, else its glyph.
            if (facts.Type.Length > 0 && facts.Why is null && face.Fits(facts.Type, step, left - side))
            {
                face.Text(side, y, face.Wide(facts.Type, step), facts.Type, step);
            }
            else
            {
                face.Add(new CardGlyph(new GraphBox(side, glyph, FamilyShape.Icon, FamilyShape.Icon), facts.Glyph, wants));
            }

            return;
        }

        face.Add(new CardGlyph(new GraphBox(side, glyph, FamilyShape.Icon, FamilyShape.Icon), facts.Glyph, wants));
        var given = Math.Min(name, left - after);
        face.Text(after, CardForms.Middle(height, CardFace.Line(named)), given, facts.Name, named, Named(facts));
        if (figure.Count > 0)
        {
            var next = after + given + FamilySpace.GlyphGap;
            string[] says = facts.Low ? [Low()] : [facts.Weak, facts.Status];

            // Beside a name in small type only what a card has the room for whose name is larger: that one says it too.
            var held = named != FamilyType.BodyStrong ? face.Wide(facts.Name, FamilyType.BodyStrong) + face.Wide(Figure(facts, FamilyType.BodyStrong, FamilyType.Body)) - given - at + FamilySpace.S1 : 0;
            if (says.FirstOrDefault(s => s.Length > 0 && next + face.Wide(s, FamilyType.Caption) + held <= left) is { } said)
            {
                face.Text(next, caption, face.Wide(said, FamilyType.Caption), said, FamilyType.Caption, ColourRole.TextSecondary);
            }
        }
    }

    /// <summary>[S-21673] Under 100 wide, and to 130 on a card too low for a name over the figure, which would keep two letters beside it: what it is, its percentage and its bar, one under the other from 4; under the bar its state in a word where that is whole.</summary>
    private static void Stack(CardFace face, DeviceFacts facts, double width, double height, double side)
    {
        var figure = Figure(facts, FamilyType.BodyStrong, FamilyType.Body);
        var least = Math.Min(side, width < CardForms.Row ? FamilySpace.S1 / 2 : FamilySpace.S1);
        var must = facts.Why is not null ? facts.Whys[^1] : facts.Low ? Low() : string.Empty;
        var x = !face.Fits(must, FamilyType.Caption, width - (2 * side)) && face.Fits(must, FamilyType.Caption, width - (2 * least)) ? least
            : figure.Count > 0 && face.Wide(figure) > width - (2 * side) && face.Wide([Digits(figure)]) > width - (2 * side) ? least
            : FamilyShape.Icon > width - (2 * side) ? least : side;
        var room = width - (2 * x);
        if (figure.Count > 0 && face.Wide(figure) > room)
        {
            figure = [Digits(figure)];
        }

        if (figure.Count > 0 && face.Wide(figure) > room)
        {
            figure = [Digits(figure) with { Step = CardFace.CaptionStrong }];
        }

        var y = figure.Count > 0 ? FamilySpace.S1 : CardForms.Middle(CardForms.Head, FamilyShape.Icon + Caption);
        if (figure.Count > 0 && facts.Type.Length > 0 && face.Fits(facts.Type, FamilyType.Caption, room))
        {
            face.Text(x, y, room, facts.Type, FamilyType.Caption, ColourRole.TextSecondary);
        }
        else
        {
            face.Add(new CardGlyph(new GraphBox(x, y, FamilyShape.Icon, FamilyShape.Icon), facts.Glyph, Glyph(facts)));
        }

        if (figure.Count == 0)
        {
            var word = facts.Why is not null ? Reason(face, facts, FamilyType.Caption, room) ?? string.Empty
                : new[] { facts.Status, facts.Type }.FirstOrDefault(w => face.Fits(w, FamilyType.Caption, room)) ?? string.Empty;
            face.Text(x, y + FamilyShape.Icon, room, word, FamilyType.Caption, ColourRole.TextSecondary);
            return;
        }

        y += Caption;
        face.Text(x, y, room, figure);
        face.Add(new CardBar(new GraphBox(x, y + Body + FamilySpace.S1, room, FamilyShape.Track), Share(facts), Fill(facts)));
        y += Body + FamilySpace.S1 + FamilyShape.Track + FamilySpace.S1;
        if (y + Caption + FamilySpace.S1 <= height)
        {
            face.Text(x, y, room, State(face, facts, room), FamilyType.Caption, ColourRole.TextSecondary);
        }
    }

    /// <summary>Whether its name stays whole beside any percentage at 28; else it stands over it.</summary>
    private static bool Beside(CardFace face, DeviceFacts facts, double width, double side)
        => face.Fits(facts.Name, FamilyType.Caption, width - (2 * side)
            - (facts.Percent is null ? 0 : face.Wide(Figure(facts with { Battery = facts.Full }, FamilyType.Big28, FamilyType.Unit(FamilyType.Big28))) + FamilySpace.ColumnGap));

    /// <summary>
    /// [S-21673] The natural card and every one as low: its name and its percentage on one line, the bar under both, what it is and its connection
    /// under that. Its glyph leads from 240 wide. From 80 high the percentage is on the larger step.
    /// </summary>
    private static void Lead(CardFace face, DeviceFacts facts, double width, double height, double side)
    {
        var step = height >= CardForms.Of(80) ? FamilyType.Big28 : FamilyType.Title;
        var need = facts.Percent is null ? 0 : face.Wide(Figure(facts with { Battery = facts.Full }, step, FamilyType.Unit(step))) + FamilySpace.ColumnGap;
        var free = width - (2 * side) - need;

        // A name that is whole only without the glyph has its room.
        var led = width >= CardForms.Of(240)
            && (face.Fits(facts.Name, FamilyType.Caption, free - FamilyShape.Icon - FamilySpace.GlyphGap) || !face.Fits(facts.Name, FamilyType.Caption, free));
        var x = side + (led ? FamilyShape.Icon + FamilySpace.GlyphGap : 0);
        var room = width - side - x;
        void Mark(double line)
        {
            if (led)
            {
                face.Add(new CardGlyph(new GraphBox(side, line + CardForms.Middle(Body, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon), facts.Glyph, Glyph(facts)));
            }
        }

        if (facts.Percent is null)
        {
            var top = CardForms.Middle(height, Body + Caption);
            var said = facts.Why is null ? facts.Status : string.Empty;
            var end = face.Wide(said, FamilyType.Caption);
            var taken = end > 0 && face.Fits(facts.Name, FamilyType.Caption, room - end - FamilySpace.ColumnGap) ? end : 0;
            Mark(top);
            Name(face, facts, x, top, taken > 0 ? room - taken - FamilySpace.ColumnGap : room, FamilyType.BodyStrong);
            if (taken > 0)
            {
                face.Text(width - side - taken, top + CardForms.Middle(Body, Caption), taken, said, FamilyType.Caption, ColourRole.TextSecondary, CardAlign.End);
            }

            var under = Reason(face, facts, FamilyType.Caption, room) ?? (taken > 0 || said.Length == 0 ? facts.Type : said);
            face.Text(x, top + Body, room, under, FamilyType.Caption, ColourRole.TextSecondary);
            return;
        }

        var line = CardFace.Line(step);
        var y = CardForms.Middle(height, line + FamilyShape.Track + FamilySpace.S1 + Caption);
        var figure = Figure(facts, step, FamilyType.Unit(step));
        var wide = face.Wide(figure);
        var first = y + CardForms.Middle(line, Body);
        Mark(first);
        Name(face, facts, x, first, room - wide - FamilySpace.ColumnGap, FamilyType.BodyStrong);
        face.Text(width - side - wide, y, wide, figure, CardAlign.End);
        y += line;
        face.Add(new CardBar(new GraphBox(x, y, room, FamilyShape.Track), Share(facts), Fill(facts)));
        Foot(face, facts, x, y + FamilyShape.Track + FamilySpace.S1, room, typed: false);
    }

    /// <summary>
    /// [S-21673] From 80 high, and under the title bar: the name (where no title bar says it), the percentage at 28, the bar and the line under it; then
    /// the other paired devices ([S-21674]), under it or, on a wide low card, beside it.
    /// </summary>
    private static void Card(CardFace face, DeviceFacts facts, DeviceRoom room, double side)
    {
        var (width, height) = (room.Width, room.Height);

        // A device without a figure is a state, no reading that comes and goes: what stands under it follows its words.
        var reading = facts.Percent is null ? Read(new CardFace(face.Wide), facts, room, side, width - side) : Room(facts, room);
        var stacked = Rows.Fit(facts.Others.Count, width - (2 * side), height - reading - RuleGap - Label, FamilySpace.S3);
        var pane = CardForms.Of(Pane);
        var beside = Rows.Fit(facts.Others.Count, width - pane - FamilySpace.S3 - side, height - FamilySpace.S1 - Label, FamilySpace.S3);
        var panes = width >= CardForms.Wide && beside.Count > 0 && height + room.Bar >= CardForms.Of(130)
            && beside.Count >= stacked.Count && (height + room.Bar < CardForms.Of(300) || beside.Count > stacked.Count);
        Read(face, facts, room, side, panes ? pane - FamilySpace.S3 : width - side);
        if (panes)
        {
            face.Add(new CardRule(new GraphBox(pane, 0, FamilyShape.Hairline, height)));
            Others(face, facts.Others, beside, pane + FamilySpace.S3, FamilySpace.S1, room);
        }
        else if (stacked.Count > 0 && width >= CardForms.Of(160))
        {
            face.Add(new CardRule(new GraphBox(side, reading + RuleGap - FamilyShape.Hairline, width - (2 * side), FamilyShape.Hairline)));
            Others(face, facts.Others, stacked, side, reading + RuleGap, room);
        }
    }

    /// <summary>Between the reading's last line and the others' label.</summary>
    private static double RuleGap => FamilySpace.S3;

    /// <summary>The others' label.</summary>
    private static double Label => CardForms.Of(24);

    private static bool Slim(double width) => width < CardForms.Of(160);

    private static double Top(DeviceRoom room) => room.Bar > 0 ? FamilySpace.S1 : FamilySpace.S2;

    /// <summary>Where the reading ends: what stands over the others, the same whatever the device says, so nothing under it moves with a reading.</summary>
    private static double Room(DeviceFacts facts, DeviceRoom room)
        => Top(room) + (room.Bar <= 0 || Slim(room.Width) ? Body : 0) + CardFace.Line(FamilyType.Big28) + (2 * FamilySpace.S1) + FamilyShape.Track + Caption + (facts.Signal.Length > 0 ? CardForms.Row : 0);

    /// <summary>The device itself from the body's top; returns where its last line ends.</summary>
    private static double Read(CardFace face, DeviceFacts facts, DeviceRoom room, double side, double end)
    {
        var y = Top(room);
        var wide = end - side;
        var slim = Slim(room.Width);

        // Under 100 high its state is worth more than the largest step: the figure at 20, all of it in the middle of the height.
        var tight = facts.Percent is not null && room.Bar <= 0 && room.Height < CardForms.Of(100);
        var step = tight ? FamilyType.Title : FamilyType.Big28;
        var gap = tight ? 0 : FamilySpace.S1;
        var typed = false;
        if (tight)
        {
            y = CardForms.Middle(room.Height, Body + CardFace.Line(step) + FamilyShape.Track + FamilySpace.S1 + Caption);
        }

        if (room.Bar <= 0)
        {
            // [S-21673] The tile of 110 x 100 says what it is in the place of a name it has no room for.
            typed = slim && !tight && facts.Percent is not null && !Named(face, facts, wide) && wide < CardForms.Of(96) && face.Fits(facts.Type, FamilyType.BodyStrong, wide) && facts.Type.Length > 0;
            Name(face, typed ? facts with { Name = facts.Type } : facts, side, y, wide, FamilyType.BodyStrong);
            y += Body;
        }
        else if (slim && facts.Percent is not null && facts.Type.Length > 0)
        {
            face.Text(side, y, wide, facts.Type, FamilyType.Body);
            y += Body;
            typed = true;
        }

        if (facts.Percent is null)
        {
            // Under its name in Caption; under the title bar in the figure's place, what it is under it.
            var titled = room.Bar > 0;
            step = titled ? FamilyType.Body : FamilyType.Caption;
            var says = facts.Why ?? facts.Status;
            y += FamilySpace.S1;
            if (says.Length > 0)
            {
                var line = CardFace.Line(step);
                var most = (int)Math.Clamp(Math.Floor((room.Height - y - (titled ? Caption : 0)) / line), 1, 3);
                var lines = face.Fits(says, step, wide) ? 1 : (int)Math.Ceiling(face.Wide(says, step) / (wide * 0.8));
                if (lines > most)
                {
                    step = Reason(face, facts, step, wide) is null ? FamilyType.Caption : step;
                    (says, lines, line) = (Reason(face, facts, step, wide) ?? says, 1, CardFace.Line(step));
                }

                if (lines <= 1)
                {
                    face.Text(side, y, wide, says, step, facts.Why is null && titled ? ColourRole.TextPrimary : ColourRole.TextSecondary);
                    y += line;
                }
                else
                {
                    face.Add(new CardText(new GraphBox(side, y, wide, lines * line), [new CardRun(says, step, ColourRole.TextSecondary)], Lines: lines));
                    y += lines * line;
                }
            }

            if (facts.Type.Length > 0 && y + Caption <= room.Height)
            {
                face.Text(side, y, wide, facts.Type, FamilyType.Caption, ColourRole.TextSecondary);
                y += Caption;
            }

            return y;
        }

        face.Text(side, y, wide, Figure(facts, step, FamilyType.Unit(step)));
        y += CardFace.Line(step) + gap;
        face.Add(new CardBar(new GraphBox(side, y, wide, FamilyShape.Track), Share(facts), Fill(facts)));
        y += FamilyShape.Track + FamilySpace.S1;
        Foot(face, facts, side, y, wide, typed);

        // [S-21676] The signal's strength is a fact for who asks for it: a row of its own under the reading.
        y += Caption;
        if (facts.Signal.Length > 0 && y + CardForms.Row <= room.Height)
        {
            var at = y + CardForms.Middle(CardForms.Row, Caption);
            var strength = face.Wide(facts.Signal, FamilyType.Caption);
            var name = BluetoothStr.Bluetooth_Device_Signal.Text();
            if (face.Fits(name, FamilyType.Caption, wide - strength - FamilySpace.S2))
            {
                face.Text(side, at, face.Wide(name, FamilyType.Caption), name, FamilyType.Caption, ColourRole.TextSecondary);
            }

            face.Text(side + wide - strength, at, strength, facts.Signal, FamilyType.Caption, align: CardAlign.End);
            y += CardForms.Row;
        }

        return y;
    }

    /// <summary>
    /// The line under the bar: what it is ("Pen · Low"), its connection at the end where both are whole (first where nobody knows what it is), a weak
    /// signal in its place. Where they are not, how it is comes before what it is. <paramref name="typed"/>: the card says what it is over the figure.
    /// </summary>
    private static void Foot(CardFace face, DeviceFacts facts, double x, double y, double room, bool typed)
    {
        var type = typed ? facts.Low ? Low() : string.Empty : Type(facts);
        var state = State(face, facts, room);
        var both = face.Wide(type, FamilyType.Caption) + FamilySpace.ColumnGap + face.Wide(state, FamilyType.Caption) <= room;
        if (!face.Fits(type, FamilyType.Caption, room) || (!facts.Low && !both && state.Length > 0))
        {
            face.Text(x, y, room, state, FamilyType.Caption, ColourRole.TextSecondary);
            return;
        }

        var own = face.Wide(type, FamilyType.Caption);
        face.Text(x, y, own, type, FamilyType.Caption, ColourRole.TextSecondary);
        var left = room - own - FamilySpace.ColumnGap;
        string[] says = [facts.Weak, facts.Status];
        if (says.FirstOrDefault(s => s.Length > 0 && face.Fits(s, FamilyType.Caption, left)) is { } said)
        {
            var wide = face.Wide(said, FamilyType.Caption);
            var ends = own > 0;
            face.Text(ends ? x + room - wide : x, y, wide, said, FamilyType.Caption, ColourRole.TextSecondary, ends ? CardAlign.End : CardAlign.Start);
        }
    }

    /// <summary>How it is in one word: low, else a weak signal, else its connection; the first that is whole in <paramref name="room"/>, else empty.</summary>
    private static string State(CardFace face, DeviceFacts facts, double room)
        => new[] { facts.Low ? Low() : string.Empty, facts.Weak, facts.Status }.FirstOrDefault(s => s.Length > 0 && face.Fits(s, FamilyType.Caption, room)) ?? string.Empty;

    /// <summary>The longest true wording of why there is nothing to read that is whole in <paramref name="room"/>; null for none.</summary>
    private static string? Reason(CardFace face, DeviceFacts facts, TypeStep step, double room) => facts.Whys.FirstOrDefault(w => face.Fits(w, step, room));

    /// <summary>Whether its name is whole on any step it may stand on.</summary>
    private static bool Named(CardFace face, DeviceFacts facts, double room) => face.Fits(facts.Name, FamilyType.Caption, room);

    /// <summary>Its name, on a smaller step where it is not whole, cut where it is on none.</summary>
    private static void Name(CardFace face, DeviceFacts facts, double x, double y, double room, TypeStep step)
    {
        foreach (var smaller in new[] { step, CardFace.CaptionStrong, FamilyType.Caption })
        {
            if (face.Fits(facts.Name, smaller, room))
            {
                face.Text(x, y + CardForms.Middle(CardFace.Line(step), CardFace.Line(smaller)), room, facts.Name, smaller, Named(facts));
                return;
            }
        }

        face.Text(x, y, room, facts.Name, step, Named(facts));
    }

    // ---- the others -------------------------------------------------------------------------------------

    /// <summary>[S-21674] How the other devices stand: on two lines of 40 where every one of them fits so, else on one of 30.</summary>
    private readonly record struct Rows(int Count, int Columns, double Height, bool Dense)
    {
        public static Rows Fit(int others, double width, double height, double gap)
        {
            if (others == 0 || width <= 0)
            {
                return default;
            }

            var columns = Math.Max(1, (int)Math.Floor((width + (2 * gap)) / (CardForms.Of(Column) + (2 * gap))));
            int In(double row) => Math.Max(0, (int)Math.Floor(height / row)) * columns;
            var dense = CardForms.Of(40);
            return In(dense) >= others ? new(others, columns, dense, true) : new(Math.Min(others, In(CardForms.Row)), columns, CardForms.Row, false);
        }
    }

    /// <summary>[S-21674] "Other devices" and as many of them as stand whole; in columns they run down first.</summary>
    private static void Others(CardFace face, IReadOnlyList<DeviceFacts> others, Rows rows, double x, double y, DeviceRoom room)
    {
        var card = room.Width;
        var end = card - (x < CardForms.Of(Pane) ? x : Math.Min(FamilySpace.S3, x));
        face.Text(x, y + CardForms.Middle(Label, Caption), end - x, BluetoothStr.Bluetooth_Device_Others.Text(), FamilyType.Caption, ColourRole.TextSecondary);
        y += Label;
        const double gap = 2 * FamilySpace.S3;
        var down = (int)Math.Ceiling(rows.Count / (double)rows.Columns);

        // On no card every figure keeps the room of a plate at its end, so none moves when it turns low.
        var wide = Math.Floor((end - x + gap) / rows.Columns) - gap - (room.Bare ? FamilySpace.S1 : 0);
        for (var i = 0; i < rows.Count; i++)
        {
            var box = new GraphBox(x + ((i / down) * (wide + gap + (room.Bare ? FamilySpace.S1 : 0))), y + ((i % down) * rows.Height), wide, rows.Height);
            if (rows.Dense)
            {
                Dense(face, others[i], box, card, room.Bare);
            }
            else
            {
                Compact(face, others[i], box, card, room.Bare);
            }
        }
    }

    private static void Compact(CardFace face, DeviceFacts facts, GraphBox box, double card, bool bare)
    {
        var y = box.Y + CardForms.Middle(box.Height, Body);
        var x = Mark(face, facts, box, y, card);
        var end = Value(face, facts, box, y, bare);
        var name = Math.Min(face.Wide(facts.Name, FamilyType.Body), end - x);
        face.Text(x, y, name, facts.Name, FamilyType.Body, Named(facts));
        var next = x + name + FamilySpace.GlyphGap;
        var says = facts.Low ? Low() : facts.Type;
        if (next + face.Wide(says, FamilyType.Caption) <= end)
        {
            face.Text(next, box.Y + CardForms.Middle(box.Height, Caption), face.Wide(says, FamilyType.Caption), says, FamilyType.Caption, ColourRole.TextSecondary);
        }
    }

    private static void Dense(CardFace face, DeviceFacts facts, GraphBox box, double card, bool bare)
    {
        var y = box.Y + CardForms.Middle(box.Height, Body + Caption);
        var under = y + Body;
        var x = Mark(face, facts, box, y, card);
        if (card < CardForms.Of(280))
        {
            // Too narrow for both beside the name: what is read stands on the line under it.
            face.Text(x, y, box.X + box.Width - x, facts.Name, FamilyType.Body, Named(facts));
            var left = Value(face, facts, box, under, bare, small: true);
            face.Text(x, under, left - x, Type(facts), FamilyType.Caption, ColourRole.TextSecondary);
            return;
        }

        var end = Value(face, facts, box, y, bare);
        var bar = card >= CardForms.Of(400) && box.Width >= CardForms.Of(300) ? 2 * FactRows.Bar : FactRows.Bar;
        var stop = facts.Percent is null ? end : Math.Min(end, box.X + box.Width - bar - FamilySpace.ColumnGap);
        face.Text(x, y, Math.Max(0, stop - x), facts.Name, FamilyType.Body, Named(facts));
        face.Text(x, under, Math.Max(0, stop - x), Type(facts), FamilyType.Caption, ColourRole.TextSecondary);
        if (facts.Percent is not null)
        {
            face.Add(new CardBar(new GraphBox(box.X + box.Width - bar, under + CardForms.Middle(Caption, FamilyShape.Track), bar, FamilyShape.Track), Share(facts), Fill(facts), Quiet: true));
        }
    }

    /// <summary>The device's glyph from 240 wide; returns where its name starts.</summary>
    private static double Mark(CardFace face, DeviceFacts facts, GraphBox box, double line, double card)
    {
        if (card < CardForms.Of(240))
        {
            return box.X;
        }

        face.Add(new CardGlyph(new GraphBox(box.X, line + CardForms.Middle(Body, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon), facts.Glyph, Glyph(facts)));
        return box.X + FamilyShape.Icon + FamilySpace.GlyphGap;
    }

    /// <summary>What is read of a device at its line's end, its state in a word where nothing is; returns where the words before it end. On no card a low figure brings its plate ([S-21675]).</summary>
    private static double Value(CardFace face, DeviceFacts facts, GraphBox box, double y, bool bare, bool small = false)
    {
        var end = box.X + box.Width;
        var figure = small ? Figure(facts, CardFace.CaptionStrong, FamilyType.Caption) : Figure(facts, FamilyType.BodyStrong, FamilyType.Body);
        var says = figure.Count > 0 ? figure : [new CardRun(facts.Why ?? facts.Status, FamilyType.Caption, ColourRole.TextSecondary)];
        var wide = face.Wide(says);
        if (wide <= 0)
        {
            return end;
        }

        if (bare && facts.Plate is { } plate)
        {
            face.Add(new CardPlate(new GraphBox(end - wide - FamilySpace.S1, y, wide + (2 * FamilySpace.S1), small ? Caption : Body), plate));
        }

        face.Text(end - wide, y + (small || figure.Count > 0 ? 0 : CardForms.Middle(Body, Caption)), wide, says, CardAlign.End);
        return end - wide - FamilySpace.ColumnGap;
    }

    // ---- words and colours ------------------------------------------------------------------------------

    /// <summary>[S-21675] "46 %": the figure in the text's colour, in the critical one when it is low; the unit quiet.</summary>
    private static IReadOnlyList<CardRun> Figure(DeviceFacts facts, TypeStep step, TypeStep unit)
    {
        if (facts.Percent is null)
        {
            return [];
        }

        // The formatter's own text whole: its digits the figure, whatever the language writes around them its unit.
        var text = facts.Battery;
        var from = text.IndexOf(text.First(char.IsDigit), StringComparison.Ordinal);
        var to = from + text[from..].TakeWhile(char.IsDigit).Count();
        var figure = new CardRun(text[from..to], step, facts.Low ? ColourRole.Critical : ColourRole.TextPrimary);
        CardRun[] runs = [new(text[..from], unit, ColourRole.TextSecondary), figure, new(text[to..], unit, ColourRole.TextSecondary)];
        return [.. runs.Where(r => r.Text.Length > 0)];
    }

    /// <summary>The digits of a figure alone, where its unit has no room.</summary>
    private static CardRun Digits(IReadOnlyList<CardRun> figure) => figure.First(r => r.Text.Any(char.IsDigit));

    private static string Low() => BluetoothStr.Bluetooth_Device_Low.Text();

    private static string Type(DeviceFacts facts) => facts.Low ? facts.Type.Length > 0 ? $"{facts.Type} · {Low()}" : Low() : facts.Type;

    private static double Share(DeviceFacts facts) => (facts.Percent ?? 0) / 100.0;

    /// <summary>[S-21675] The bar's fill: the accent, critical when low.</summary>
    private static ColourRole Fill(DeviceFacts facts) => facts.Low ? ColourRole.Critical : ColourRole.Accent;

    /// <summary>[S-21675] A device that is not there is quieter, never a warning: its name a level down, its glyph two.</summary>
    private static ColourRole Named(DeviceFacts facts) => facts.Why is null ? ColourRole.TextPrimary : ColourRole.TextSecondary;

    private static ColourRole Glyph(DeviceFacts facts) => facts.Why is null ? ColourRole.TextSecondary : ColourRole.TextTertiary;
}
