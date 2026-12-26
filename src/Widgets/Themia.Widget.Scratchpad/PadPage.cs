using Themia.Core.Notes;
using Themia.Sdk.WinUI;

namespace Themia.Widget.Scratchpad;

/// <summary>What a scratchpad can show.</summary>
internal enum PadState
{
    /// <summary>A picture of the widget, or a host that keeps no drawings: a pad of its own that is never saved.</summary>
    Unbound,

    /// <summary>The drawing, which can be drawn on.</summary>
    Ready,

    /// <summary>The drawing this widget shows was deleted.</summary>
    Deleted,

    /// <summary>Its file could not be read, or holds no drawing: it is left as it is.</summary>
    Unreadable,
}

/// <summary>
/// [S-24565] One widget's hold on the drawing it shows: read from the pool, written back whole after each stroke, and read again when another widget wrote it.
/// Without a pool it is a drawing in memory alone.
/// </summary>
internal sealed class PadPage
{
    /// <summary>The drawing as it was last read or written: what the pool tells of our own change is not read again.</summary>
    private string? _text;

    /// <summary>The drawings kept on this PC.</summary>
    public INotes? Pool { get; set; }

    /// <summary>The one shown.</summary>
    public string? Id { get; private set; }

    /// <summary>What is on the pad; an empty one where there is none to show.</summary>
    public PadDrawing Drawing { get; private set; } = new();

    public PadState State { get; set; } = PadState.Unbound;

    /// <summary>There is a pad to draw on.</summary>
    public bool Drawable => State is PadState.Ready or PadState.Unbound;

    /// <summary>The drawing's name; empty where it has none.</summary>
    public string Name => Pool?.Find(Id)?.Title ?? string.Empty;

    /// <summary>Show the drawing <paramref name="id"/> as the pool has it now. True when the strokes on the pad are others than before.</summary>
    public bool Show(string? id)
    {
        if (!string.Equals(id, Id, StringComparison.Ordinal))
        {
            (Id, _text) = (id, null);
        }

        if (Pool is not { } pool || Id is null)
        {
            return false;
        }

        var read = pool.Read(Id);
        if (read.Status == NoteReadStatus.Found && string.Equals(read.Text, _text, StringComparison.Ordinal))
        {
            return false;
        }

        var drawing = read.Status == NoteReadStatus.Found ? PadDrawing.Read(read.Text) : null;
        State = drawing is not null ? PadState.Ready : read.Status == NoteReadStatus.Missing ? PadState.Deleted : PadState.Unreadable;
        Drawing = drawing ?? new PadDrawing();
        _text = drawing is null ? null : read.Text;
        return true;
    }

    /// <summary>Hand the drawing to the pool, for its file and for every other widget showing it.</summary>
    public void Save()
    {
        if (State == PadState.Ready && Pool is { } pool)
        {
            _text = Drawing.Write();
            pool.Write(Id, _text);
        }
    }
}
