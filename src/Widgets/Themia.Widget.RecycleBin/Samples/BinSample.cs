using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.Widget.RecycleBin;

/// <summary>
/// [S-21697] The bin of the sample day: 37 invented items of Robin's, 1.2 GB, the oldest deleted weeks and the last 42 minutes before the
/// sample moment. Never this PC's.
/// </summary>
internal static class BinSample
{
    private const long Kb = 1024, Mb = 1024 * Kb;

    /// <summary>Name, folder, bytes, hours before the sample moment.</summary>
    private static readonly (string Name, string Folder, long Size, double HoursAgo)[] Deleted =
    [
        ("Lisbon offsite.mp4", "Downloads", 640 * Mb, 74),
        ("Team photo originals.zip", "Pictures", 288 * Mb, 266),
        ("Onboarding flow v1.pptx", "Documents", 94 * Mb, 122),
        ("Whiteboard scans.pdf", "Desktop", 61 * Mb, 194),
        ("Northwind kickoff.mp4", "Downloads", 48 * Mb, 314),
        ("Brand guidelines old.pptx", "Documents", 22 * Mb, 290),
        ("Rollout plan v1.pptx", "Documents", 14 * Mb, 338),
        ("Office tour.mp4", "Downloads", 11 * Mb, 410),
        ("Floor plan draft.pdf", "Documents", 9 * Mb, 434),
        ("Logo export.zip", "Desktop", 8 * Mb, 458),
        ("Workshop slides.pptx", "Documents", 7 * Mb, 482),
        ("Harbour photo.jpg", "Pictures", 6 * Mb, 506),
        ("Price list 2025.pdf", "Downloads", 5 * Mb, 530),
        ("Budget 2027 copy.xlsx", "Desktop", 57 * Kb, 0.7),
        ("Store listing v1.txt", "Documents", 3 * Kb, 2.5),
        ("1-1 notes old.docx", "Documents", 23 * Kb, 19),
        ("Expenses September.xlsx", "Documents", 40 * Kb, 50),
        ("Release notes 4.1.docx", "Documents", 33 * Kb, 75),
        ("Meeting notes old.md", "Desktop", 5 * Kb, 98),
        ("Travel form.pdf", "Downloads", 210 * Kb, 146),
        ("Seating plan.xlsx", "Desktop", 18 * Kb, 170),
        ("Invoice template.docx", "Documents", 27 * Kb, 200),
        ("Agenda draft.docx", "Desktop", 16 * Kb, 218),
        ("Survey export.csv", "Downloads", 92 * Kb, 242),
        ("Screenshot 12.png", "Pictures", 840 * Kb, 270),
        ("Screenshot 11.png", "Pictures", 790 * Kb, 271),
        ("Contact list.csv", "Downloads", 12 * Kb, 300),
        ("Poster draft.png", "Pictures", 1900 * Kb, 326),
        ("Welcome mail.txt", "Documents", 2 * Kb, 350),
        ("Checklist.md", "Desktop", 4 * Kb, 374),
        ("Hotel options.docx", "Documents", 36 * Kb, 398),
        ("Parking map.pdf", "Downloads", 640 * Kb, 446),
        ("Quarterly numbers Q2.xlsx", "Documents", 84 * Kb, 548),
        ("Old signature.png", "Pictures", 48 * Kb, 610),
        ("Ideas.txt", "Desktop", 2 * Kb, 700),
        ("Draft reply.docx", "Documents", 19 * Kb, 810),
        ("Holiday rota.xlsx", "Documents", 25 * Kb, 984),
    ];

    public static RecycleBinState State { get; } = new(Deleted.Length, 1_288_490_189);

    /// <summary>
    /// The items. Their files stand empty in the sample folder, so the shell draws each type's own icon; null (logged there) where they
    /// could not be written, then an item's icon is the plain file's.
    /// </summary>
    public static IReadOnlyList<RecycleBinItem> Items()
    {
        var folder = SampleFiles.Write("Bin", [.. Deleted.Select(d => new SampleFile(d.Name, 0, d.HoursAgo))]) ?? @"C:\Users\Robin\Bin";
        return [.. Deleted.Select(d => new RecycleBinItem(Path.Combine(folder, d.Name), d.Name, d.Folder, d.Size, SampleDay.HoursAgo(d.HoursAgo), IsFolder: false))];
    }
}
