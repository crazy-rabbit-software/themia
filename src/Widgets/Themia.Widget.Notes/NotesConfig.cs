using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;

namespace Themia.Core.Model;

/// <summary>
/// [S-1346] Which note a Notes widget shows. The note itself lives in the note store
/// (<c>Themia.Core.Notes.NoteStore</c>), not here: a note outlives the widget, the view and the
/// layout it was written in, and two widgets can show one note.
/// </summary>
public sealed class NotesConfig : WidgetConfig, IHeaded
{
    /// <summary>
    /// The note shown, or null for none yet — a new widget gets a new note of its own on first show.
    /// Validated by the store before it ever reaches a path ([S-1342]).
    /// </summary>
    public string? NoteId { get; set; }

    /// <summary>
    /// [S-24807] Its first note is the introduction to Themia instead of an empty one: the first-run desktop's. Off again once
    /// that note is made, and written only while on.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Introduces { get; set; }

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up. Its title is the note's own.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-20160] The head repaired.</summary>
    public override IReadOnlyList<string> Repair() => [.. RollUps.Repair(this, "notes")];

    /// <summary>
    /// A copy shows the same note: copy and paste duplicates the window onto the note, not the note
    /// (original S-12 — two views of one document).
    /// </summary>
    public override WidgetConfig Clone() => new NotesConfig
    {
        NoteId = NoteId,
        Introduces = Introduces,
        Head = Head.Clone(),
    };
}
