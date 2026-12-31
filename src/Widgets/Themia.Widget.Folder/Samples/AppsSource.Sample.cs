using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>[S-11850] The apps' sample: some every Windows 11 PC has, never the user's own list.</summary>
internal sealed partial class AppsSource
{
    private static readonly IReadOnlyList<InstalledApp> Sample =
    [
        App("Calculator", "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App"),
        new("Character Map", "Windows Tools", @"C:\Windows\System32\charmap.exe"),
        App("Clock", "Microsoft.WindowsAlarms_8wekyb3d8bbwe!App"),
        new("File Explorer", string.Empty, @"C:\Windows\explorer.exe"),
        new("Magnifier", "Accessibility", @"C:\Windows\System32\Magnify.exe"),
        App("Microsoft Store", "Microsoft.WindowsStore_8wekyb3d8bbwe!App"),
        App("Notepad", "Microsoft.WindowsNotepad_8wekyb3d8bbwe!App"),
        new("On-Screen Keyboard", "Accessibility", @"C:\Windows\System32\osk.exe"),
        App("Photos", "Microsoft.Windows.Photos_8wekyb3d8bbwe!App"),
        new("Registry Editor", "Windows Tools", @"C:\Windows\regedit.exe"),
        new("Remote Desktop Connection", "Accessories", @"C:\Windows\System32\mstsc.exe"),
        App("Settings", "windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel"),
        App("Snipping Tool", "Microsoft.ScreenSketch_8wekyb3d8bbwe!App"),
        new("Task Manager", "System", @"C:\Windows\System32\Taskmgr.exe"),
        App("Terminal", "Microsoft.WindowsTerminal_8wekyb3d8bbwe!App"),
    ];

    private static InstalledApp App(string name, string id) => new(name, string.Empty, LaunchTargets.ShellPrefix + LaunchTargets.AppsFolderName + @"\" + id);

    public override void ShowSample()
    {
        _apps = Sample;
        Show();
    }
}
