using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using FactRow = Themia.Sdk.Cards.FactRow;
using FactValue = Themia.Sdk.Cards.FactValue;

namespace Themia.Widget.DriveFacts;

/// <summary>
/// [S-22300]..[S-22307] What each drive fact says: its drive, and the PC's others where they answer the next question, as its kind's record
/// (<see cref="FactCard"/>). Where it stands is the card's. A fact Windows does not give is left out. Pure.
/// </summary>
internal static class DriveFactRules
{
    /// <summary>The record before the first walk has come back: the drive by its letter alone.</summary>
    public static FactCard Waiting(Locale locale, MetricKind kind, string letter)
        => new Says(locale, kind, new DriveEntry(letter + "\\", VolumeKind.Unknown, DriveState.Pending), []).Off(Strings.Get(locale, Str.Facts_Reading));

    /// <summary><paramref name="kind"/>'s record of <paramref name="drive"/>, <paramref name="all"/> the drives of the walk.</summary>
    public static FactCard Of(Locale locale, MetricKind kind, DriveEntry drive, IReadOnlyList<DriveEntry> all)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(drive);
        ArgumentNullException.ThrowIfNull(all);
        var says = new Says(locale, kind, drive, all);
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

    private sealed class Says(Locale locale, MetricKind kind, DriveEntry drive, IReadOnlyList<DriveEntry> all)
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

        private FactCard Of(params IReadOnlyList<FactFigure> figures) => new(kind.Class, Names, figures) { Tags = Tags };

        /// <summary>The record without a reading: why. A drive that is not there now names itself by its letter alone.</summary>
        public FactCard Off(string why) => FactCard.Unread(kind.Class, Names, Tags, why);

        // ---- pieces and rows, each null where Windows does not say it -----------------------------------------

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

        private static IReadOnlyList<FactLine> Rows(params ReadOnlySpan<FactLine?> rows)
        {
            var known = new List<FactLine>(rows.Length);
            foreach (var row in rows)
            {
                if (row is not null)
                {
                    known.Add(row);
                }
            }

            return known;
        }

        private FactLine? FreeRow => drive.Known ? FactLine.Of(T(DriveFactsStr.DriveFacts_Row_Free), Space(drive.Free)) with { Held = Most } : null;

        private FactLine? UsedRow => drive.Known ? FactLine.Of(T(DriveFactsStr.DriveFacts_Row_Used), Space(drive.Used)) with { Held = Most } : null;

        private FactLine? SizeRow => drive.Known ? FactLine.Of(T(DriveFactsStr.DriveFacts_Row_Size), Space(drive.Total)) : null;

        private FactLine? FormatRow => drive.FileSystem.Length > 0 ? FactLine.Of(T(DriveFactsStr.DriveFacts_Row_FileSystem), drive.FileSystem) : null;

        private FactLine? KindRow => Word is { } word ? FactLine.Of(T(DriveFactsStr.DriveFacts_Row_Kind), word, Short) : null;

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
            var rest = free ? UsedSaid : FreeSaid;

            // Beside a whole of few units a part under one has a digit more than the whole: "0.87 of 1.8 TB".
            FactFigure Pair(double part) => FactBytes.Figures(locale, part, drive.Total)[0];
            var now = FactBytes.Figures(locale, room, drive.Total);
            var level = FactLevels.Drive(locale, drive);
            return Of(now[0] with { Held = [Pair(drive.Total), Pair(FactBytes.WidestAlone(drive.Total))] }, FactFigure.Read(percent) with { Held = [FactFigure.Read(All)] }) with
            {
                Dot = FactFigure.Read(percent) is { Parts: [var only] } ? FactFigure.Of(only.Number) : null,

                // One quantity leads until the box holds both: the share, with the amounts under it, then the amount of the whole.
                Limit = new FactWords(now[0].Text) { Held = [new(Pair(drive.Total).Text), new(Pair(FactBytes.WidestAlone(drive.Total)).Text)] },
                Level = level,

                // On one line the drive's own name has the room: the rest is what the figure leaves of the whole.
                Line = Said(level?.Said),
                Tile = Said(level?.Said, rest),
                SmallPicture = new FactRail(share),
                Picture = new FactRail(share, Held(percent, All, s => T(free ? DriveFactsStr.DriveFacts_Said_Free : DriveFactsStr.DriveFacts_Said_Used, "space", s)), rest),
                Context = Said(rest, Format),
                ContextTall = Said(Format, Word is { } word ? (FactWords)word : null),
                Rows = Rows(free ? UsedRow : FreeRow, FormatRow),
                Causes = Others(free),
                GaugeNames = Tags,
                Marks = free ? [.1, .3] : [.7, .9],
            };
        }

        /// <summary>
        /// [S-22303] The room on the PC's other disks, the fullest first: what can be made free there is the next question. Sticks and shares
        /// come and go and are not asked.
        /// </summary>
        private FactCauses? Others(bool free)
        {
            var rows = all
                .Where(d => d is { Kind: VolumeKind.Fixed, Known: true } && !string.Equals(d.Root, drive.Root, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(d => d.UsedFraction)
                .ThenBy(d => d.Root, StringComparer.OrdinalIgnoreCase)
                .Select(d => Other(d, free))
                .ToList();
            return rows.Count > 0 ? new FactCauses(T(free ? DriveFactsStr.DriveFacts_Others_Free : DriveFactsStr.DriveFacts_Others_Used), rows, First: true) : null;
        }

        private FactLine Other(DriveEntry other, bool free)
        {
            var room = free ? other.Free : other.Used;
            var used = other.UsedFraction ?? 0;
            return new FactLine(new FactRow(DriveRules.Title(locale, other), FactValue.Figure(FactBytes.Of(locale, room, other.Total)))
            {
                Shorter = [other.Letter],
                Share = free ? 1 - used : used,
                BarRole = DriveRules.Role(other),
            })
            {
                Keeps = true,
                Held = HeldTime.Widest([FactBytes.Of(locale, other.Total, other.Total), FactBytes.Of(locale, FactBytes.WidestAlone(other.Total), other.Total)]),
            };
        }

        public FactCard Capacity() => !drive.Known
            ? Off(DriveRules.SpaceLine(locale, drive))
            : Of(FactFigure.Read(Space(drive.Total))) with
            {
                Context = Said(FreeSaid, Label, Format),
                Rows = Rows(FreeRow, UsedRow, FormatRow),
            };

        public FactCard FileSystem() => drive.FileSystem.Length == 0
            ? Off(drive.State == DriveState.Ready ? T(DriveFactsStr.DriveFacts_Off_NotReported) : DriveRules.SpaceLine(locale, drive))
            : Of(FactFigure.Of(drive.FileSystem)) with
            {
                Kind = FigureKind.Text,
                Glyph = DriveRules.Glyph(drive),
                Context = Said(Label, Word is { } word ? (FactWords)word : null),
                Rows = Rows(KindRow, SizeRow, FreeRow),
            };

        public FactCard Type() => Word is not { } word
            ? Off(DriveRules.SpaceLine(locale, drive))
            : Of([FactFigure.Of(word), .. Short.Select(s => FactFigure.Of(s))]) with
            {
                Kind = FigureKind.Text,
                Glyph = DriveRules.Glyph(drive),

                // An empty reader is still a disc drive; why it has no size is the next thing to say. A share that is not there says so itself.
                Note = drive.State is DriveState.NoMedia or DriveState.Pending ? new FactWords(DriveRules.SpaceLine(locale, drive)) : null,
                Context = Said(Label, Format),
                Rows = Rows(FormatRow, SizeRow, FreeRow),
            };

        /// <summary>The kind in one short word, the longest first.</summary>
        private IReadOnlyList<string> Short => drive.Kind switch
        {
            VolumeKind.Removable => [T(DriveFactsStr.DriveFacts_Short_Usb)],
            VolumeKind.Optical => [T(DriveFactsStr.DriveFacts_Short_Cd)],
            VolumeKind.Network => [T(DriveFactsStr.DriveFacts_Short_Network), T(DriveFactsStr.DriveFacts_Short_Net)],
            VolumeKind.RamDisk => [T(DriveFactsStr.DriveFacts_Short_Ram)],
            _ => [T(DriveFactsStr.DriveFacts_Short_Local)],
        };
    }
}
