#if DEBUG
using Themia.App.Shell.Gallery;

namespace Themia.App.Shell;

/// <summary>[S-69] The Debug build's renders and checks: each one's <see cref="RenderCommand"/>, by its class. A new render adds its line here.</summary>
internal static partial class RenderCommands
{
    /// <summary>[S-15900] The host's loads that draw later are the page's work: a render's settle waits for them.</summary>
    static partial void Starting() => Services.LoadWatch.Listener = RenderSettle.Track;

    /// <summary>[S-15900] How long the command waited for its pages, and how many it never saw settle.</summary>
    static partial void Ended() => RenderSettle.Report();

    private static partial IEnumerable<RenderCommand> Gallery() =>
    [
        WidgetRender.Command,
        WidgetBatch.Command,
        CatalogDump.Command,
        CatalogDump.States,
        CatalogDump.Library,
        ShowcaseCommand.Command,
        DisplaysCheck.Command,
        DisplayChangesCheck.Command,
        FullScreenCheck.Command,
        StayBehindCheck.Command,
        PeekCheck.Command,
        EditModeCheck.Command,
        CornerOrderCheck.Command,
        AddViewCheck.Command,
        ViewBackgroundCheck.Command,
        ScaledRender.Command,

        // the real-host checks and the benches
        DeskSelectCheck.Command,
        FirstDragCheck.Command,
        DragBench.Command,
        LassoBench.Command,
        UiBench.Command,
        LayoutCycleCheck.Command,
        StartupCheck.Command,
        SwitchCheck.Command,
        ResourceCheck.Command,
        DropCheck.Command,
        DeskFilesCheck.Command,
        DesktopItemsCheck.Command,
        DesktopMenuCheck.Command,

        // pages
        EditBarRender.Command,
        EditBarRender.Typing,
        RefreshCheck.Command,
        FileQueryCheck.Command,
        DeselectCheck.Command,
        PaintStyleCheck.Command,
        FadeCheck.Command,
        TitlesCheck.Command,
        LinksCheck.Command,
        IconPickerRender.Command,
        IconPickerRender.Check,
        ViewBarRender.Command,
        MenuRender.Command,
        LayoutEditorRender.Command,
        NoticeRender.Command,
        WidgetGalleryRender.Command,
        WidgetGalleryRender.Check,

        // scenes
        MotionRender.Command,
        DesktopRender.Command,
        DragRender.Command,
        GridRender.Command,
        SceneRender.Command,
        SceneRender.Recipe,
        SceneRender.View,
        FamilyCheckRender.Command,
        ColoursCheck.Command,
        LevelsCheck.Command,
        InlineCheckRender.Command,
        StillTextCheck.Command,
        TextSelectionCheck.Command,
        FullViewCheck.Command,
        ListDrawCheck.Command,
        HeadFoldCheck.Command,
        TypedTextCheck.Command,
        MeterDrawCheck.Command,
        TypeTokensCheck.Command,
        FillFitCheck.Command,
        SettingsCheck.Command,
        ListColumnsCheck.Command,
        LentMenuCheck.Command,
        MenusCheck.Command,
        MenuGroundCheck.Command,
        MenuRowCheck.Command,
        MenuHandlesCheck.Command,
        StillPartsCheck.Command,
        KeptTypesCheck.Command,
        InstalledAppsCheck.Command,
        ClockStyleRender.Command,
        SmoothGraphRender.Command,
        GraphMovesCheck.Command,
        SpansCheck.Command,
        PictureBaseRender.Command,
        TileRender.Command,
    ];
}
#endif
