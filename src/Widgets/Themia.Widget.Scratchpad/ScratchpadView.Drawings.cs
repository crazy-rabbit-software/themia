using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Notes;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Scratchpad;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24565]..[S-24568] Which drawing the pad shows: the drawings kept on this PC, by the rules of the notes. A widget with none yet gets one of its own the first time
/// it is shown; one whose drawing was deleted says so and is handed no other; renaming or deleting one here does it for every widget showing it; what is drawn
/// in one stands in the others as the stroke ends.
/// </summary>
internal sealed partial class ScratchpadView
{
    private readonly IWidgetHost _host;
    private readonly HeadPicker _picker;

    /// <summary>[S-24567] What the widget says instead of a drawing it cannot show.</summary>
    private readonly MessageView _message = new() { Margin = default, Visibility = Visibility.Collapsed };

    /// <summary>[S-24565] The drawing on the pad, and the pool it is kept in.</summary>
    private readonly PadPage _page = new();

    private PadDrawing Drawing => _page.Drawing;

    /// <summary>The drawing is still kept, so it has a name.</summary>
    private bool Named => _page.State != PadState.Deleted;

    /// <summary>Find the drawing this widget shows, and stand it on the pad.</summary>
    private void Resolve()
    {
        if (_detached)
        {
            return;
        }

        if (_page.Pool is { } pool && string.IsNullOrEmpty(_config.DrawingId) && _surface is { IsPreview: false } surface)
        {
            _config.DrawingId = pool.Create(ScratchpadStr.Scratchpad_Drawing.Text());
            surface.RequestSave();
        }

        if (!string.Equals(_config.DrawingId, _page.Id, StringComparison.Ordinal))
        {
            // What is under way was drawn on the other one: it goes there.
            CommitStroke();
            ReleaseCapture();
        }

        Load();
        Stand();
    }

    /// <summary>The shown drawing as the pool has it now; strokes that are others take the undo steps with them, whose strokes are not on this pad.</summary>
    private bool Load()
    {
        if (!_page.Show(_config.DrawingId))
        {
            return false;
        }

        AbandonStroke();
        _undo.Forget();
        if (IsFullScreen)
        {
            Repaper();
        }

        return true;
    }

    private void OnPoolChanged(string? id)
    {
        // Our own stroke is on the pad already; a name that changed, or another widget's stroke, is not.
        if (!_detached && (id is null || string.Equals(id, _page.Id, StringComparison.Ordinal)) && (Load() || id is null))
        {
            Stand();
        }
    }

    /// <summary>[S-24567] The message in the pad's place where there is no drawing to show, and the name in the bar as it is now.</summary>
    private void Say()
    {
        _face.Visibility = _page.Drawable ? Visibility.Visible : Visibility.Collapsed;
        _picker.Want(true);
        _frame.Head.Renames = Named ? _frame.Rename : null;
        _frame.Retitle();
        _fullName?.Text = _frame.Head.Title;
        if (_page.Drawable)
        {
            _message.Hide();
        }
        else
        {
            var gone = _page.State == PadState.Deleted;
            _message.Show(
                gone ? StatusKind.Setup : StatusKind.Problem,
                (gone ? ScratchpadStr.Scratchpad_Deleted : ScratchpadStr.Scratchpad_Unreadable).Text(),
                gone ? new ItemStateAction(ScratchpadStr.Scratchpad_ChooseDrawing.Text(), _picker.Open) : null);
        }

        TellUnsaved();
    }

    /// <summary>"Not saved, trying again" beside the name while the last write failed, in the warning's colour; nothing otherwise.</summary>
    private void TellUnsaved()
    {
        if (!_detached)
        {
            ShowUnsaved(_page.State == PadState.Ready && _page.Pool?.WriteFailed == true);
        }
    }

    private void ShowUnsaved(bool unsaved)
        => _frame.Head.Phrase = ItemFact.Of(unsaved ? ScratchpadStr.Scratchpad_NotSaved.Text() : string.Empty, ColourRole.Caution);

    // ---- the picker and what it does ([S-24568]) ------------------------------------------------------

    private IReadOnlyList<HeadChoice> PickerLines(IReadOnlyList<NoteMeta> kept, string? shownId = null)
        => HeadChoices.Documents(kept, shownId ?? _page.Id, ScratchpadStr.Scratchpad_Drawing.Text(), ScratchpadStr.Scratchpad_NewDrawing.Text(), Pick, New, DateTimeOffset.Now);

    /// <summary>Show another drawing in this widget.</summary>
    private void Pick(string id)
    {
        if (_detached || string.Equals(id, _config.DrawingId, StringComparison.Ordinal))
        {
            return;
        }

        _config.DrawingId = id;
        _surface?.RequestSave();
        Resolve();
    }

    private void New()
    {
        if (_page.Pool is { } pool && !_detached)
        {
            Pick(pool.Create(ScratchpadStr.Scratchpad_Drawing.Text()));
        }
    }

    /// <summary>[S-24567] The bar's rename box is the drawing's name, in every widget showing it; one left empty is the widget's.</summary>
    private void Rename(string typed)
    {
        if (_page.Id is { } id)
        {
            _page.Pool?.Rename(id, typed.Length > 0 ? typed : ScratchpadStr.Widget_Scratchpad_Label.Text());
        }
    }

    /// <summary>[S-24568] Delete after asking: a drawing cannot be recovered. Every widget showing it, this one too, then says it was deleted.</summary>
    private async Task DeleteAsync(string id)
    {
        try
        {
            if (_page.Pool?.Find(id) is { } kept
                && await ConfirmDialog.AskAsync(this, ScratchpadStr.Scratchpad_DeleteQuestion.Text(), Str.Common_Delete.Text(), ScratchpadStr.Scratchpad_DeleteBody.Format(("name", kept.Title))).ConfigureAwait(true)
                && !_detached)
            {
                _page.Pool?.Delete(id);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "could not delete the drawing", ex);
        }
    }
}
