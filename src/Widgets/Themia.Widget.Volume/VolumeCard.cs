using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Volume;

/// <summary>[S-21013] What a volume card shows, whatever its size.</summary>
/// <param name="Status">Whether the device could be read; null: Core Audio has not answered yet.</param>
/// <param name="Level">The device's level, 0..1.</param>
/// <param name="CanSet">Whether changes are allowed: else a bar in the slider's place, no button, and the outputs are not pressed.</param>
/// <param name="Output">The device the level is of.</param>
/// <param name="Outputs">The outputs connected, the one in use first.</param>
/// <param name="Heard">The apps that are heard, in the mixer's order; empty also while they have not been read.</param>
/// <param name="Missing">[S-1221] The name of a chosen device that is not connected.</param>
public sealed record ShownVolume(AudioStatus? Status, double Level, bool Muted, bool CanSet, string Output, IReadOnlyList<AudioDevice> Outputs, IReadOnlyList<MixerRow> Heard, string Missing = "");

/// <summary>
/// [S-21013] The volume card's arrangement: the level's card (<see cref="LevelCard"/>) with its mute button, then the outputs, then what
/// is playing. Pure.
/// </summary>
public static class VolumeCard
{
    /// <summary>The names of its rows: the outputs, the one row that says what plays, and a row for every app that is heard.</summary>
    public const int Outputs = 0, Playing = 1, Apps = 2;

    /// <summary>The most outputs a card lists; there are two before there is a list at all.</summary>
    private const int MostOutputs = 4, LeastOutputs = 2;

    /// <summary>[S-21015] The rows a list of the apps stands for at least: under it the one row says them all.</summary>
    private const int LeastApps = 3;

    /// <summary>The outputs in the order a card lists them: the one in use, then Windows' own.</summary>
    public static IReadOnlyList<AudioDevice> Order(IReadOnlyList<AudioDevice> devices, string? used)
        => [.. devices.Where(d => d.Id == used), .. devices.Where(d => d.Id != used)];

    /// <summary>[S-21015] Whether a card of this size can say what is playing with <paramref name="outputs"/> connected: what it reads the sessions for.</summary>
    public static bool ReadsApps(double width, double height, int outputs)
    {
        var form = LevelCard.Shape(width, height);
        if (form is CardForm.Strip or CardForm.Line or CardForm.Stack)
        {
            return false;
        }

        return form == CardForm.Halves || outputs < LeastOutputs || RowsHold(form, width, height, outputs);
    }

    /// <summary>
    /// [S-21016] What the card says where there is no level to set (null: there is one, or no answer yet): the message base's, its reason a ladder of
    /// wordings, the mixer's own.
    /// </summary>
    public static ItemListState? State(ShownVolume shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        static ItemListState Says(StatusKind kind, string sentence, VolumeStr shorter)
            => new(kind, sentence) { Shorter = [shorter.Text()], Nameless = true };

        return shown.Status switch
        {
            null or AudioStatus.Ready => null,
            AudioStatus.NoDevice => Says(StatusKind.Empty, VolumeStr.WidgetsC_Volume_NoDevice.Text(), VolumeStr.Volume_NoOutput),
            AudioStatus.DeviceMissing => Says(StatusKind.Empty, VolumeStr.WidgetsC_Volume_NotConnected.Format(("device", shown.Missing)), VolumeStr.Volume_NotConnected),
            _ => Says(StatusKind.Problem, VolumeStr.WidgetsC_Volume_Unavailable.Text(), VolumeStr.Volume_NotAvailable),
        };
    }

    /// <summary>The card of a level there is, or of one not answered yet.</summary>
    public static LevelPlan Of(double width, double height, TextWidth wide, bool bare, ShownVolume shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var said = Said(shown);
        var form = LevelCard.Form(width, height, said, wide, bare);

        // [S-21013] From 600 wide the level has the left half whatever plays, so its slider and its button never move under the hand.
        var halved = form == CardForm.Halves;
        var (left, right) = halved ? CardForms.Halves(width, height, bare) : (new GraphBox(0, 0, width, height), default);
        if (said.State == LevelState.Pending || form is CardForm.Strip or CardForm.Line or CardForm.Stack)
        {
            return new LevelPlan([LevelCard.First(form, left.Width, height, said, wide, bare)], [], []);
        }

        // An app's icon tells it from the others; with none known a column of one glyph tells nothing, and the names start on the inset.
        var pictured = shown.Heard.Any(a => a.Path is { Length: > 0 });
        var apps = shown.Heard.Select(a => new FactRow(a.Name) { Share = a.Level, Main = true, Led = pictured }).ToList();
        var from = form == CardForm.Block ? LevelCard.BlockFoot : CardForms.Head;
        var listed = Listed(height - from, shown.Outputs.Count);
        var rest = Left(form, height, shown.Outputs.Count);
        var one = !halved && apps.Count > 0 && RowsHold(form, width, height, shown.Outputs.Count);
        var context = said.State == LevelState.Muted ? VolumeStr.Volume_BackTo.Format(("level", said.Figure))
            : listed > 0 ? string.Empty
            : shown.Outputs.Count < LeastOutputs && apps.Count > 0 && !one && !halved ? VolumeStr.Volume_AppsPlaying.Plural(apps.Count)
            : shown.Output;
        var level = LevelCard.First(form, left.Width, height, said with
        {
            Context = context,
            ContextWidest = said.State == LevelState.Muted ? VolumeStr.Volume_BackTo.Format(("level", said.Widest)) : string.Empty,
            ContextCuts = context == shown.Output,
        }, wide, bare);
        var rows = new List<LevelRows>();
        var captions = new List<LevelText>();
        if (listed > 0)
        {
            rows.Add(new LevelRows(Outputs, new GraphBox(0, from, left.Width, listed * CardForms.Row), [.. shown.Outputs.Take(listed).Select(d => new FactRow(d.Name) { Main = true, Led = true })]));
        }

        if (halved && apps.Count > 0)
        {
            // Its text stands level with the name in the left half, and its rows with the rows there.
            var fit = FactRows.Count(apps.Count, height - CardForms.Row - LevelCard.Foot);
            if (fit < Math.Min(apps.Count, LeastApps))
            {
                rows.Add(One(shown, right.X, CardForms.HalfTop + LevelCard.Top(height), right.Width));
            }
            else
            {
                captions.Add(Caption(right.X, CardForms.Of(13), right.Width, bare, apps.Count, fit));
                rows.Add(new LevelRows(Apps, new GraphBox(right.X, CardForms.Row, right.Width, fit * CardForms.Row), apps[..fit]));
            }
        }
        else if (one)
        {
            var top = from + (listed * CardForms.Row);
            var fit = FactRows.Count(apps.Count, rest - CardForms.Row);
            if (rest < CardForms.Of(120))
            {
                rows.Add(One(shown, 0, top, width));
            }
            else
            {
                captions.Add(Caption(0, top + CardForms.Of(10), width, bare, apps.Count, fit));
                rows.Add(new LevelRows(Apps, new GraphBox(0, top + CardForms.Row, width, fit * CardForms.Row), apps[..fit]));
            }
        }

        return new LevelPlan([level], captions, rows);
    }

    /// <summary>[S-21014] How many outputs stand in <paramref name="room"/>: none under two of them.</summary>
    private static int Listed(double room, int outputs)
    {
        var fit = FactRows.Count(Math.Min(outputs, MostOutputs), room);
        return fit >= LeastOutputs ? fit : 0;
    }

    /// <summary>The height left under the outputs.</summary>
    private static double Left(CardForm form, double height, int outputs)
    {
        var room = height - (form == CardForm.Block ? LevelCard.BlockFoot : CardForms.Head);
        return room - (Listed(room, outputs) * CardForms.Row);
    }

    /// <summary>[S-21015] Whether what is playing stands under the line: after every output a card lists, so a higher card never trades the one for the other.</summary>
    private static bool RowsHold(CardForm form, double width, double height, int outputs)
    {
        var room = height - (form == CardForm.Block ? LevelCard.BlockFoot : CardForms.Head);
        var due = outputs < LeastOutputs ? 0 : Math.Min(outputs, MostOutputs);
        return LevelCard.HoldsRows(form, width) && Listed(room, outputs) == due && Left(form, height, outputs) >= CardForms.Row + LevelCard.Foot;
    }

    /// <summary>[S-21015] What is playing in one row.</summary>
    private static LevelRows One(ShownVolume shown, double x, double y, double width)
        => new(Playing, new GraphBox(x, y, width, CardForms.Row),
            [new FactRow(Str.WidgetsB_Mixer_Detail_Playing.Text(), [.. PlayingApps.Says(shown.Heard, width < CardForms.Of(260)).Append(LocaleFormat.Integer(shown.Heard.Count)).Select(FactValue.Plain)])]);

    /// <summary>What stands over the apps' rows: "Playing now", or how many play where not all of them have a row.</summary>
    private static LevelText Caption(double x, double y, double width, bool bare, int heard, int rows)
    {
        var says = rows < heard ? VolumeStr.Volume_AppsPlaying.Plural(heard) : VolumeStr.Volume_PlayingNow.Text();
        var side = CardForms.Side(bare);
        return new LevelText(new GraphBox(x + side, y, width - (2 * side), Math.Ceiling(FamilyType.Caption.LineHeight)), FactValue.Plain(says), FamilyType.Caption, ColourRole.TextSecondary);
    }

    private static LevelSaid Said(ShownVolume shown)
    {
        var percent = VolumeRules.Percent(shown.Level);
        var state = shown.Status switch
        {
            null => LevelState.Pending,
            _ when shown.Muted => LevelState.Muted,
            _ => shown.CanSet ? LevelState.Set : LevelState.Fixed,
        };
        return new LevelSaid(VolumeStr.Widget_Volume_Label.Text(), VolumeStr.Volume_Sound.Text(), state, percent, Formatting.Percent(percent / 100.0), Formatting.Percent(1))
        {
            MutedWord = Str.WidgetsB_Mixer_Detail_Muted.Text(),
            Button = shown.CanSet,
            Drags = shown.CanSet,
        };
    }
}
