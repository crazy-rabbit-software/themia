namespace Themia.Core.Widgets;

/// <summary>[S-21691] What became of putting one item back.</summary>
public enum RecycleBinRestore
{
    /// <summary>The shell took it back to its folder (a name that is taken there it asks about itself).</summary>
    Done,

    /// <summary>The bin no longer holds it: emptied, or restored elsewhere, since it was listed.</summary>
    Gone,

    /// <summary>The bin holds it and the shell would not put it back.</summary>
    Refused,
}
