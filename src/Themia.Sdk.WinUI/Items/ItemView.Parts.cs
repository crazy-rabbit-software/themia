using Themia.Sdk.Bases;

namespace Themia.Sdk.WinUI.Items;

/// <summary>[S-20740] What a lone row draws, for a face that shares its card between the row and a part of its own (a graph).</summary>
public sealed partial class ItemView
{
    /// <summary>Its parts at scale 1; null before it was first drawn.</summary>
    internal RowParts? LoneParts
    {
        get
        {
            if (_drawn is not null && _parts is null)
            {
                // Read with every part shown: the next fit lays its form anew.
                _parts = ReadParts();
                _fit = null;
            }

            return _parts;
        }
    }
}
