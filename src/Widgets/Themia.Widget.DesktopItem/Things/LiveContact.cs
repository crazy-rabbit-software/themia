using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Services.Accounts;
using Themia.App.Services.Office;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Diagnostics;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Samples;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-24161]..[S-24164] A person, out of the address book the contacts widgets read, theirs asked for once for all of them. Opened, it writes to them, else
/// calls them, as a click on their card; without their account it opens the Accounts page.
/// </summary>
internal sealed class LiveContact(IWidgetHost host) : LiveThing(host)
{
    private readonly CancellationTokenSource _gone = new();
    private IOfficeSource? _source;
    private Synced<IReadOnlyList<Contact>>? _book;
    private bool _reading;
    private bool _again;

    protected override void Begin(Ticker ticker)
    {
        if (Host.IsPreview)
        {
            _ = SamplePhotoAsync();
            return;
        }

        if (!Thing.Chosen || Host.Office is not { } source)
        {
            return;
        }

        _source = source;
        source.Changed += OnSourceChanged;
        _ = ReadAsync();
    }

    /// <summary>The source says when a book was synced, which it does on its own clock: nothing is polled here.</summary>
    private void OnSourceChanged()
    {
        Changed();
        _ = ReadAsync();
    }

    private bool SignedIn => Thing.Which is { } account && _source?.Accounts(HostFeatures.Contacts).Any(a => a.Id == account) == true;

    private Contact? Person => SignedIn ? DeskThings.PersonOf(Thing, _book?.Value) : null;

    /// <summary>The book off the shelf, then the photo of who is in it. One read at a time; one asked for meanwhile runs after it.</summary>
    private async Task ReadAsync()
    {
        if (_reading)
        {
            _again = true;
            return;
        }

        _reading = true;
        var gone = _gone.Token;
        try
        {
            do
            {
                _again = false;
                if (_source is not { } source || !SignedIn)
                {
                    return;
                }

                _book = await source.ContactsAsync(Thing.Which!, ContactRules.MostAsked, force: false, gone).ConfigureAwait(true);
                Changed();
                if (_drawsPhoto && Person is { } person)
                {
                    await ShowPhotoAsync((await source.PhotoAsync(person, gone).ConfigureAwait(true)).Value, gone).ConfigureAwait(true);
                }
            }
            while (_again);
        }
        catch (OperationCanceledException)
        {
            // ignore: the icon is gone, or stands for someone else
        }
        catch (Exception ex)
        {
            Log.Warn("desktop-icon", "a contact could not be read", ex);
        }
        finally
        {
            _reading = false;
        }
    }

    // ---- the photo -----------------------------------------------------------------------------------

    /// <summary>The side a made-up photo is drawn at, over any icon's.</summary>
    private const int PhotoSide = 192;

    private bool _drawsPhoto;
    private byte[]? _photoOf;
    private ImageSource? _photo;

    /// <inheritdoc />
    public override ImageSource? Cover => Host.IsPreview || Person is not null ? _photo : null;

    /// <summary>[S-24164] The photo is asked for only while the icon draws it: a row has no tile.</summary>
    public override void Follow(DeskThingFace? face, bool row)
    {
        var draws = !row && face?.State == DeskThingState.Here;
        if (draws == _drawsPhoto)
        {
            return;
        }

        _drawsPhoto = draws;
        if (draws)
        {
            _ = ReadAsync();
        }
    }

    /// <summary>The picture of <paramref name="bytes"/> on the tile; the same ones are drawn already, null is none that could be asked for, so the last stands.</summary>
    private async Task ShowPhotoAsync(byte[]? bytes, CancellationToken gone)
    {
        if (bytes is null || ReferenceEquals(bytes, _photoOf))
        {
            return;
        }

        _photoOf = bytes;
        _photo = await NowPlayingFeed.DecodeAsync(bytes, gone).ConfigureAwait(true);
        Changed();
    }

    private async Task SamplePhotoAsync()
    {
        var gone = _gone.Token;
        try
        {
            await ShowPhotoAsync(await SamplePictureFiles.PortraitPngAsync(PhotoSide).ConfigureAwait(true), gone).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // ignore: the picture of the icon is gone
        }
        catch (Exception ex)
        {
            Log.Warn("desktop-icon", "the sample photo could not be drawn", ex);
        }
    }

    // ---- what is drawn and done ----------------------------------------------------------------------

    public override DeskThingFace Face(Locale locale)
        => Host.IsPreview ? DeskThings.SampleContact(locale, Thing) : DeskThings.Contact(locale, Thing, SignedIn, _book, DateTimeOffset.Now);

    public override IReadOnlyList<FileCommand> Commands => Host.IsPreview ? [] : DeskThings.ContactCommands(Person);

    public override void Run(FileCommand command)
    {
        // The book may be another since the menu opened: it does what its line says of the person as they are now, or nothing.
        switch (command)
        {
            case FileCommand.SendEmail:
                Reach(ContactLinkKind.Email, Person?.Email);
                break;
            case FileCommand.Call:
                Reach(ContactLinkKind.Call, Person?.Phone);
                break;
            case FileCommand.CopyEmail:
                Copy(Person?.Email);
                break;
            case FileCommand.CopyPhone:
                Copy(Person?.Phone);
                break;
            default:
                base.Run(command);
                break;
        }
    }

    public override bool OpensNothing => !Host.IsPreview && SignedIn && (Person is not { } person || ContactRules.EnterLink(person) is null);

    public override bool Open()
    {
        if (Host.IsPreview)
        {
            return true;
        }

        if (!SignedIn)
        {
            Host.ShowAccounts();
        }
        else if (Person is { } person && ContactRules.EnterLink(person) is { } link)
        {
            Reach(link.Kind, link.Value);
        }

        return true;
    }

    private void Reach(ContactLinkKind kind, string? value)
    {
        if (value is not null && Host.Launcher.OpenContactLink(kind, value) is not LaunchOutcome.Opened and var outcome)
        {
            Log.Warn("desktop-icon", $"a contact's icon did not open what it should ({outcome})");
        }
    }

    private void Copy(string? text)
    {
        if (text is not null && !Host.CopyText(text))
        {
            Log.Warn("desktop-icon", "could not copy a contact's address or number");
        }
    }

    public override void Dispose()
    {
        if (_source is { } source)
        {
            source.Changed -= OnSourceChanged;
        }

        _source = null;
        _gone.Cancel();
        _gone.Dispose();
        base.Dispose();
    }
}
