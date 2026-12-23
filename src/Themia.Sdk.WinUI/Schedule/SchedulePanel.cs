using Microsoft.UI.Xaml;
using Themia.Sdk.Items;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI.Cards;

namespace Themia.Sdk.WinUI.Schedule;

/// <summary>
/// [S-21872] A drawn part of the schedule: its texts and fills are written once for what it shows and its size (<see cref="Write"/>), every other
/// pass only stands them where they are, so a pass never asks for the next.
/// </summary>
public abstract partial class SchedulePanel : PlacedPanel
{
    private readonly List<(UIElement Part, GraphBox Box)> _stands = [];
    private (double Width, double Height, double Line)? _written;

    /// <summary>Write and stand (<see cref="Stand"/>) the parts for this size.</summary>
    protected abstract void Write(double width, double height);

    /// <summary>What it shows changed.</summary>
    protected void Changed()
    {
        _written = null;
        Again();
    }

    protected void Stand(UIElement part, GraphBox box) => _stands.Add((part, box));

    protected sealed override void Lay(double width, double height)
    {
        // A row's height carries the user's text size.
        var size = (width, height, EventRowLayout.Dense);
        if (_written != size)
        {
            _written = size;
            _stands.Clear();
            Write(width, height);
        }

        foreach (var (part, box) in _stands)
        {
            Put(part, box);
        }
    }
}
