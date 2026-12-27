using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Readings;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>
/// [S-22623] A shape drawn again with every reading: its outline is written as path data and handed over as one object, and only when it is another.
/// Built of a geometry a bar, eight cards made hundreds of objects a second, which the garbage collector stopped the UI thread for.
/// </summary>
public sealed class DrawnPath
{
    private string _data = string.Empty;

    public Path Shape { get; } = new();

    /// <summary>Draw <paramref name="data"/> (<see cref="PathText"/>); empty: nothing.</summary>
    public void Show(string data)
    {
        if (data != _data)
        {
            _data = data;
            Shape.Data = data.Length == 0 ? null : (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), data);
        }
    }
}
