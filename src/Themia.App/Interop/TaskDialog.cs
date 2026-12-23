using System.Runtime.InteropServices;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;

namespace Themia.App.Interop;

/// <summary>
/// [S-20681] Windows' own dialog (<c>TaskDialogIndirect</c>, comctl32 version 6, which <c>app.manifest</c> asks for) over a
/// window of ours: a question, what happens, the buttons given and Windows' Cancel, the default. Modal to its owner; shown
/// from a thread of its own, so the desktop goes on drawing while it is up.
/// </summary>
internal static unsafe partial class TaskDialog
{
    private const string Scope = "dialog";

    /// <summary>IDCANCEL: Cancel, Escape and the dialog's close button.</summary>
    private const int Cancel = 2;

    /// <summary>TDCBF_CANCEL_BUTTON.</summary>
    private const int CancelButton = 0x0008;

    /// <summary>TDF_ALLOW_DIALOG_CANCELLATION, TDF_USE_COMMAND_LINKS, TDF_POSITION_RELATIVE_TO_WINDOW, TDF_RTL_LAYOUT.</summary>
    private const int AllowCancel = 0x0008, CommandLinks = 0x0010, OverOwner = 0x1000, RightToLeft = 0x2000;

    /// <summary>TD_WARNING_ICON, MAKEINTRESOURCE(-1).</summary>
    private const nint WarningIcon = 0xFFFF;

    /// <summary>The first of our buttons' ids, past Windows' own (IDOK 1 to IDCONTINUE 11).</summary>
    private const int FirstButton = 100;

    /// <summary>
    /// Ask, and which of <paramref name="buttons"/> was pressed; null for Cancel, a closed dialog and one that could not be
    /// shown (logged).
    /// </summary>
    public static Task<int?> AskAsync(nint owner, string title, string question, string detail, IReadOnlyList<string> buttons)
    {
        var answer = new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                answer.SetResult(Ask(owner, title, question, detail, buttons));
            }
            catch (Exception ex)
            {
                answer.SetException(ex);
            }
        })
        {
            IsBackground = true,
            Name = "Themia dialog",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return answer.Task;
    }

    private static int? Ask(nint owner, string title, string question, string detail, IReadOnlyList<string> buttons)
    {
        var texts = new nint[buttons.Count];
        var items = new Button[buttons.Count];
        try
        {
            for (var i = 0; i < buttons.Count; i++)
            {
                texts[i] = Marshal.StringToCoTaskMemUni(buttons[i]);
                items[i] = new Button { Id = FirstButton + i, Text = texts[i] };
            }

            fixed (char* titleText = title, questionText = question, detailText = detail)
            fixed (Button* first = items)
            {
                var config = new Config
                {
                    Size = (uint)sizeof(Config),
                    Owner = owner,
                    Flags = AllowCancel | OverOwner | (buttons.Count > 1 ? CommandLinks : 0) | (TextDirection.IsRightToLeft(Strings.Current) ? RightToLeft : 0),
                    CommonButtons = CancelButton,
                    Title = titleText,
                    MainIcon = WarningIcon,
                    MainInstruction = questionText,
                    Content = detailText,
                    ButtonCount = (uint)items.Length,
                    Buttons = first,
                    DefaultButton = Cancel,
                };
                var result = TaskDialogIndirect(&config, out var pressed, 0, 0);
                if (result < 0)
                {
                    Log.Error(Scope, $"Windows did not show the dialog \"{title}\" (0x{result:X8}); taken as Cancel");
                    return null;
                }

                var at = pressed - FirstButton;
                return at >= 0 && at < items.Length ? at : null;
            }
        }
        finally
        {
            foreach (var text in texts)
            {
                Marshal.FreeCoTaskMem(text);
            }
        }
    }

    /// <summary>TASKDIALOG_BUTTON: commctrl.h packs it to one byte.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct Button
    {
        public int Id;
        public nint Text;
    }

    /// <summary>TASKDIALOGCONFIG, packed to one byte: 160 bytes on 64-bit Windows.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct Config
    {
        public uint Size;
        public nint Owner;
        public nint Instance;
        public int Flags;
        public int CommonButtons;
        public char* Title;
        public nint MainIcon;
        public char* MainInstruction;
        public char* Content;
        public uint ButtonCount;
        public Button* Buttons;
        public int DefaultButton;
        public uint RadioButtonCount;
        public nint RadioButtons;
        public int DefaultRadioButton;
        public char* VerificationText;
        public char* ExpandedInformation;
        public char* ExpandedControlText;
        public char* CollapsedControlText;
        public nint FooterIcon;
        public char* Footer;
        public nint Callback;
        public nint CallbackData;
        public uint Width;
    }

    [LibraryImport("comctl32.dll")]
    private static partial int TaskDialogIndirect(Config* config, out int pressed, nint radioButton, nint verified);
}
