using Microsoft.UI.Xaml.Controls;
using Themia.Core.Shell;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell;

/// <summary>
/// [S-25087] What lies between the open windows and the desktop called up over them: the theme's own ground, nearly solid, so text in
/// either theme's ink reads on it over any window. One plain colour that the surface draws once; a blur of the windows would be made
/// anew for a whole display with every frame any of them draws. There only while the desktop is up.
/// </summary>
internal sealed partial class DesktopWindow
{
    private Border? _peekGround;

    internal void ShowPeekGround(bool on)
    {
        if (on == (_peekGround is not null) || (_closed && on))
        {
            return;
        }

        // [S-25021] All of it is to be seen while it is up.
        PassFade();
        if (_peekGround is { } gone)
        {
            _root.Children.Remove(gone);
            _peekGround = null;
            return;
        }

        // Never hit: a click on it is a click on the empty desktop.
        _peekGround = new Border { Background = ShellBrush.Of(ShellRole.CardBase), Opacity = DesktopPeek.GroundOpacity, IsHitTestVisible = false };
        _root.Children.Insert(0, _peekGround);
    }

#if DEBUG
    internal bool PeekGroundForCheck => _peekGround is not null;
#endif
}
