using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;

namespace Themia.Widget.DriveFacts;

/// <summary>
/// [S-22300]..[S-22307] What each drive fact says, as its kind's record
/// (<see cref="FactCard"/>). Where it stands is the card's. A fact Windows does not give is left out. Pure.
/// </summary>
internal static class DriveFactRules
{
    /// <summary>The record before the first walk has come back: the drive by its letter alone.</summary>
    public static FactCard Waiting(Locale locale, MetricKind kind, string letter)
        => new Says(locale, kind, new DriveEntry(letter + "\\", VolumeKind.Unknown, DriveState.Pending)).Off(Strings.Get(locale, Str.Facts_Reading));

    /// <summary><paramref name="kind"/>'s record of <paramref name="drive"/>.</summary>
    public static FactCard Of(Locale locale, MetricKind kind, DriveEntry drive)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(drive);
        var says = new Says(locale, kind, drive);
        return kind.Key switch
        {
            "free" => says.Share(free: true),
            "used" => says.Share(free: false),
            "capacity" => says.Capacity(),
            "fileSystem" => says.FileSystem(),
            "type" => says.Type(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind.Key, "no drive fact"),
        };
    }

    private sealed class Says(Locale locale, MetricKind kind, DriveEntry drive)
    {
        private string T(DriveFactsStr id) => id.Text(locale);

        private string T(DriveFactsStr id, string name, string value) => id.Format(locale, (name, value));

        // ---- its names ------------------------------------------------------------------------------------

        /// <summary>
        /// "Free on System (C:)" where the drive has a name of its own, then "Free on C:": a name every drive of its kind has ("Local Disk") is
        /// not worth the room.
        /// </summary>
        private IReadOnlyList<string> Titled(DriveFactsStr sentence)
            => Named ? [T(sentence, "drive", DriveRules.Title(locale, drive)), T(sentence, "drive", drive.Letter)] : [T(sentence, "drive", drive.Letter)];

        private bool Named => drive.Label.Trim().Length > 0 || (drive.Kind == VolumeKind.Network && drive.Share.Length > 0);

        /// <summary>The drive's own name without its letter, which the card's name says: "System", "media (\\nas)", as it is written.</summary>
        private FactWords? Label => Named ? new(drive.Label.Trim() is { Length: > 0 } label ? label : DriveRules.ShareLabel(drive.Share)) { AsIs = true } : null;

        private IReadOnlyList<string> Names => kind.Key switch
        {
            "free" => Titled(DriveFactsStr.DriveFacts_Name_Free),
            "used" => Titled(DriveFactsStr.DriveFacts_Name_Used),
            "capacity" => [T(DriveFactsStr.DriveFacts_Name_Size, "drive", drive.Letter)],
            "fileSystem" => [T(DriveFactsStr.DriveFacts_Name_FileSystem, "drive", drive.Letter), T(DriveFactsStr.DriveFacts_Name_Format, "drive", drive.Letter)],
            _ => [T(DriveFactsStr.DriveFacts_Name_KindOfDrive, "drive", drive.Letter), T(DriveFactsStr.DriveFacts_Name_Kind, "drive", drive.Letter), T(DriveFactsStr.DriveFacts_Name_Drive, "drive", drive.Letter)],
        };

        private IReadOnlyList<string> Tags => kind.Key switch
        {
            "free" => [T(DriveFactsStr.DriveFacts_Tag_Free, "drive", drive.Letter), drive.Letter],
            "used" => [T(DriveFactsStr.DriveFacts_Tag_Used, "drive", drive.Letter), drive.Letter],
            "capacity" => [T(DriveFactsStr.DriveFacts_Tag_Size, "drive", drive.Letter), drive.Letter],
            _ => [drive.Letter],
        };

        private FactCard Of(params IReadOnlyList<FactFigure> figures) => new(Names, figures) { Tags = Tags };

        /// <summary>The record without a reading: why. A drive that is not there now names itself by its letter alone.</summary>
        public FactCard Off(string why) => FactCard.Unread(Names, Tags, why);

        // ---- pieces, each null where Windows does not say it -----------------------------------------

        /// <summary>[S-22301] An amount of the drive said alone, in its own unit (<see cref="FactBytes"/>).</summary>
        private string Space(ulong part) => FactBytes.Amount(locale, part, drive.Total);

        /// <summary>[S-21976] The room every amount said alone keeps: the whole's or that of a part in the unit under it ("888 GB" on 1.8 TB), whichever is wider.</summary>
        private string Most => HeldTime.Widest([FactBytes.Amount(locale, drive.Total, drive.Total), FactBytes.Amount(locale, FactBytes.WidestAlone(drive.Total), drive.Total)]);

        private string All => Formatting.Percent(locale, 1);

        private static FactWords Held(string now, string most, Func<string, string> say) => new(say(now)) { Held = [say(most)] };

        private FactWords? FreeSaid => drive.Known ? Held(Space(drive.Free), Most, s => T(DriveFactsStr.DriveFacts_Said_Free, "space", s)) : null;

        private FactWords? UsedSaid => drive.Known ? Held(Space(drive.Used), Most, s => T(DriveFactsStr.DriveFacts_Said_Used, "space", s)) : null;

        private FactWords? Format => drive.FileSystem.Length > 0 ? new(drive.FileSystem) { AsIs = true } : null;

        /// <summary>Explorer's word for the kind of drive; a drive that is gone has none ([S-14670]).</summary>
        private string? Word => drive.State == DriveState.Missing ? null : DriveRules.Description(locale, drive with { FileSystem = string.Empty });

        private static IReadOnlyList<FactWords> Said(params ReadOnlySpan<FactWords?> pieces)
        {
            var said = new List<FactWords>(pieces.Length);
            foreach (var piece in pieces)
            {
                if (piece is not null)
                {
                    said.Add(piece);
                }
            }

            return said;
        }

        // ---- the kinds ----------------------------------------------------------------------------------------

        public FactCard Share(bool free)
        {
            if (drive.UsedFraction is not { } used)
            {
                return Off(DriveRules.SpaceLine(locale, drive));
            }

            var room = free ? drive.Free : drive.Used;
            var share = free ? 1 - used : used;
            var percent = Formatting.Percent(locale, share);

            // Beside a whole of few units a part under one has a digit more than the whole: "0.87 of 1.8 TB".
            FactFigure Pair(double part) => FactBytes.Figures(locale, part, drive.Total)[0];
            var now = FactBytes.Figures(locale, room, drive.Total);
            var (level, figure) = (FactLevels.Drive(locale, drive), FactFigure.Read(percent) with { Held = [FactFigure.Read(All)] });
            return Of(now[0] with { Held = [Pair(drive.Total), Pair(FactBytes.WidestAlone(drive.Total))] }, figure) with
            {
                // One quantity leads until the box holds both: the share, with the amounts under it, then the amount of the whole.
                Limit = new FactWords(now[0].Text) { Held = [new(Pair(drive.Total).Text), new(Pair(FactBytes.WidestAlone(drive.Total)).Text)] },
                Level = level,

                // The amount of the whole says the rest of it too: no line repeats that.
                Says = level?.Said is null && !FactMeter.Leads(figure) ? new FactWords() : null,
                Share = share,
                Context = Said(free ? UsedSaid : FreeSaid, Format),
            };
        }

        public FactCard Capacity() => !drive.Known
            ? Off(DriveRules.SpaceLine(locale, drive))
            : Of(FactFigure.Read(Space(drive.Total))) with
            {
                Context = Said(FreeSaid, Label, Format),
            };

        public FactCard FileSystem() => drive.FileSystem.Length == 0
            ? Off(drive.State == DriveState.Ready ? T(DriveFactsStr.DriveFacts_Off_NotReported) : DriveRules.SpaceLine(locale, drive))
            : Of(FactFigure.Of(drive.FileSystem)) with
            {
                Context = Said(Label, Word is { } word ? (FactWords)word : null),
            };

        public FactCard Type() => Word is not { } word
            ? Off(DriveRules.SpaceLine(locale, drive))
            : Of(FactFigure.Of(word)) with
            {
                // An empty reader is still a disc drive; why it has no size is the next thing to say. A share that is not there says so itself.
                Note = drive.State is DriveState.NoMedia or DriveState.Pending ? new FactWords(DriveRules.SpaceLine(locale, drive)) : null,
                Context = Said(Label, Format),
            };
    }
}
