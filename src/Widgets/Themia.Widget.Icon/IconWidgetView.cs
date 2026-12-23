using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.Widget.Icon;

/// <summary>
/// [S-15010] The Icon widget's view on the one icon face ([S-15001]): the glyph its config picked, or the star, and the name the
/// person gave it; it reads nothing and opens nothing, so it lights nothing.
/// </summary>
internal sealed partial class IconWidgetView(IWidgetHost host, IconKind kind) : IconView(host, kind)
{
    protected override IconShown Shown(WidgetConfig config)
        => config is IconWidgetConfig icon ? new IconShown(IconChoice.Drawn(icon.Glyph, IconWidgetModule.Default), icon.Name) : new IconShown(IconWidgetModule.Default);
}
