using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Samples;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-24084] [S-24085] What Windows is playing, through the feed the Now playing widget has (<see cref="NowPlayingFeed"/>): told when it changes,
/// asked for nothing on a clock. A picture of an icon (Add icon's page) shows the sample song and listens to no player.
/// </summary>
internal sealed class LivePlaying(IWidgetHost host) : LiveThing(host)
{
    private NowPlayingFeed? _feed;

    private NowPlaying Now => Host.IsPreview ? NowPlayingFeed.SampleTrack(SampleDay.Now) : _feed?.Now ?? NowPlaying.Of(MusicState.Loading);

    protected override void Begin(Ticker ticker)
    {
        if (Host.IsPreview)
        {
            _ = ReadAsync(static async token => await NowPlayingFeed.DecodeAsync(await SamplePictureFiles.CoverPngAsync(CoverSide).ConfigureAwait(true), token).ConfigureAwait(true));
            return;
        }

        _feed = new NowPlayingFeed(Host.Media, Changed);
        Hold(_feed);
        _feed.Attach(DispatcherQueue.GetForCurrentThread());
    }

    public override DeskThingFace Face(Locale locale) => DeskThings.Playing(locale, Thing, Now);

    /// <summary>The side a made-up cover is drawn at, over any icon's.</summary>
    private const int CoverSide = 192;

    private ImageSource? _cover;
    private string? _coverOf;
    private CancellationTokenSource? _reading;

    /// <inheritdoc />
    public override ImageSource? Cover => _cover;

    /// <summary>[S-24084] The cover is read once a song, and only for an icon that draws it: a row has no tile. The last one stands until the next is there.</summary>
    public override void Follow(DeskThingFace? face, bool row)
    {
        if (_feed is not { } feed || row)
        {
            return;
        }

        var of = (face?.Shows as PictureTile)?.Key;
        if (of == _coverOf)
        {
            return;
        }

        _coverOf = of;
        _reading?.Cancel();
        if (of is null)
        {
            _cover = null;
            return;
        }

        _ = ReadAsync(feed.ArtworkAsync);
    }

    private async Task ReadAsync(Func<CancellationToken, Task<BitmapImage?>> read)
    {
        using var reading = new CancellationTokenSource();
        _reading = reading;
        try
        {
            var cover = await read(reading.Token).ConfigureAwait(true);
            if (!reading.IsCancellationRequested)
            {
                _cover = cover;
                Changed();
            }
        }
        catch (OperationCanceledException)
        {
            // ignore: another song's cover is read in its place, or the icon is gone
        }
        catch (Exception ex)
        {
            Log.Warn("desktop-icon", "the cover of what is playing could not be read", ex);
        }
        finally
        {
            if (ReferenceEquals(_reading, reading))
            {
                _reading = null;
            }
        }
    }

    public override IReadOnlyList<FileCommand> Commands => _feed is null ? [] : DeskThings.Transport(Now);

    public override void Run(FileCommand command)
    {
        switch (command)
        {
            // The menu may stand open while the song is paused elsewhere: it does what its line says, never the opposite.
            case FileCommand.Play:
            case FileCommand.Pause:
                if (Now.State == (command == FileCommand.Pause ? MusicState.Playing : MusicState.Paused))
                {
                    _feed?.PlayPause();
                }

                break;
            case FileCommand.NextTrack:
                _feed?.Press(MediaTransport.Next);
                break;
            case FileCommand.PreviousTrack:
                _feed?.Press(MediaTransport.Previous);
                break;
            default:
                base.Run(command);
                break;
        }
    }

    private CardOpen? Player => Now.HasTrack ? CardOpen.App(Now.AppId) : null;

    public override bool OpensNothing => Player is null;

    public override bool Open()
    {
        if (!Host.IsPreview && Player is { } player && Host.Launcher.OpenCard(player) is not LaunchOutcome.Opened and var outcome)
        {
            Log.Warn("desktop-icon", $"the player of what is playing did not open ({outcome})");
        }

        return true;
    }

    public override void Dispose()
    {
        _reading?.Cancel();
        _feed = null;
        base.Dispose();
    }
}
