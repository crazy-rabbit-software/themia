using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>[S-20495] A row a kind draws itself that takes the design's divider as every list's row does (<see cref="Divide"/>).</summary>
public abstract partial class RuledRow : Grid, IRuledRow
{
    private Rectangle? _line;
    private bool _follows;
    private double _text;

    protected RuledRow() => RowRule.Track(this);

    /// <summary>Whether it follows another row, and where its text starts from its start edge.</summary>
    protected void Divide(bool follows, double text)
    {
        (_follows, _text) = (follows, text);
        Rule();
    }

    void IRuledRow.Rule() => Rule();

    private void Rule() => RowRule.Draw(this, ref _line, _follows, _text);
}
