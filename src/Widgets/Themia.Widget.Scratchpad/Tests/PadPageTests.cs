using Themia.Core.Model;
using Themia.Core.Notes;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Scratchpad.Tests;

/// <summary>The drawings of this PC, in memory, told of as the host's pool tells.</summary>
internal sealed class DrawingPool : INotes
{
    private readonly Dictionary<string, (string Title, string Text)> _kept = [];

    public event Action<string?>? Changed;

    public event Action? SaveStateChanged;

    public IReadOnlyList<NoteMeta> Notes => [.. _kept.Select(k => new NoteMeta(k.Key, k.Value.Title, 0))];

    public bool WriteFailed => false;

    public bool Saving => false;

    public NoteMeta? Find(string? id) => Notes.FirstOrDefault(n => n.Id == id);

    public NoteRead Read(string? id) => id is not null && _kept.TryGetValue(id, out var one) ? new(NoteReadStatus.Found, one.Text) : NoteRead.Missing;

    public string Create(string baseName, string content = "")
    {
        var id = $"d{_kept.Count + 1}";
        _kept[id] = (baseName, content);
        Changed?.Invoke(null);
        return id;
    }

    public void Write(string? id, string content)
    {
        if (id is not null && _kept.TryGetValue(id, out var one))
        {
            _kept[id] = one with { Text = content };
            Changed?.Invoke(id);
        }
    }

    public void Rename(string id, string title)
    {
        _kept[id] = _kept[id] with { Title = title };
        Changed?.Invoke(null);
    }

    public void Delete(string id)
    {
        _kept.Remove(id);
        Changed?.Invoke(null);
        SaveStateChanged?.Invoke();
    }
}

/// <summary>[S-24567] A scratchpad's hold on the drawing it shows.</summary>
public sealed class PadPageTests
{
    private readonly DrawingPool _pool = new();

    private PadPage Showing(string id)
    {
        var page = new PadPage { Pool = _pool };
        page.Show(id);
        _pool.Changed += _ => page.Show(page.Id);
        return page;
    }

    private static InkStroke Stroke(double x) => new() { Color = "#0078D4", Width = 3, Points = [x, 0.5, 0.5, x] };

    [Fact]
    public void S24567_two_widgets_on_one_drawing_stay_equal()
    {
        var id = _pool.Create("Plan");
        var (one, other) = (Showing(id), Showing(id));

        one.Drawing.Strokes.Add(Stroke(0.1));
        one.Drawing.Across = 480;
        one.Save();
        other.Drawing.Strokes.Add(Stroke(0.2));
        other.Save();

        Assert.Equal([0.1, 0.2], one.Drawing.Strokes.Select(s => s.Points[0]));
        Assert.Equal(480, other.Drawing.Across);
        Assert.Equal(one.Drawing.Write(), other.Drawing.Write());
    }

    [Fact]
    public void S24567_what_a_widget_wrote_itself_is_not_read_again()
    {
        var page = Showing(_pool.Create("Plan"));
        page.Drawing.Strokes.Add(Stroke(0.1));
        var drawing = page.Drawing;
        page.Save();

        // The undo steps hold the strokes on the pad: they stay the same ones.
        Assert.Same(drawing, page.Drawing);
        Assert.False(page.Show(page.Id));
    }

    [Fact]
    public void S24567_another_drawing_leaves_the_first_as_it_was()
    {
        var (a, b) = (_pool.Create("A"), _pool.Create("B"));
        var page = Showing(a);
        page.Drawing.Strokes.Add(Stroke(0.1));
        page.Save();

        Assert.True(page.Show(b));
        Assert.Empty(page.Drawing.Strokes);
        page.Drawing.Strokes.Add(Stroke(0.7));
        page.Save();
        page.Show(a);
        Assert.Equal(0.1, Assert.Single(page.Drawing.Strokes).Points[0]);
    }

    [Fact]
    public void S24567_a_deleted_drawing_is_told_and_never_comes_back()
    {
        var id = _pool.Create("Plan");
        var page = Showing(id);
        _pool.Delete(id);

        Assert.Equal((PadState.Deleted, false), (page.State, page.Drawable));
        page.Drawing.Strokes.Add(Stroke(0.1));
        page.Save();
        Assert.Null(_pool.Find(id));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("""{"strokes":7}""")]
    public void S24567_a_damaged_drawing_is_told_and_not_written_over(string text)
    {
        var id = _pool.Create("Plan", text);
        var page = Showing(id);

        Assert.Equal(PadState.Unreadable, page.State);
        page.Save();
        Assert.Equal(text, _pool.Read(id).Text);
    }

    [Fact]
    public void S24567_what_is_no_stroke_in_a_file_is_left_out()
    {
        var drawing = PadDrawing.Read("""{"strokes":[null,{"color":null,"width":3,"points":null},{"color":"#0078D4","width":3,"points":[0.1,0.2]}],"shape":1.5}""")!;

        Assert.Equal([0, 2], drawing.Strokes.Select(s => s.Points.Count));
        Assert.Equal(1.5, drawing.Shape);
        Assert.Empty(PadDrawing.Read(string.Empty)!.Strokes);
        Assert.Empty(PadDrawing.Read("""{"strokes":null}""")!.Strokes);
    }

    [Fact]
    public void Without_a_pool_the_pad_is_drawn_on_in_memory()
    {
        var page = new PadPage();
        page.Show(null);
        page.Drawing.Strokes.Add(Stroke(0.1));
        page.Show(null);

        Assert.True(page.Drawable);
        Assert.Single(page.Drawing.Strokes);
    }
}
