using Themia.Core.Links;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-11950] [S-11962] [S-24533] A whole card that is one drive (`LinkCardState`, what `LinkCard` draws): the card under the pointer shows its hover
/// and says its drive; every other card stays as it is, one of the same drive too.
/// </summary>
public sealed class ViewLinksCardTests
{
    private static readonly DriveLink C = new("C:");
    private static readonly DriveLink D = new("D:");

    private static LinkCardState Card(LinkBoard board, DriveLink? drive)
        => new(board.Join().Point) { Ties = LinkTie.All([LinkTie.It(LinkTopics.HoveredDrive, drive)]) };

    [Fact]
    public void S11962_the_card_under_the_pointer_shows_its_hover()
    {
        var board = new LinkBoard();
        var disk = Card(board, C);

        disk.Enter(wholeCard: true);

        // Owner, 2026-11-19: "when hovering over a widget it also does not show the hover effect".
        Assert.Equal(LinkLight.Pointed, disk.Light);
        Assert.Equal(C, board.Peek(LinkTopics.HoveredDrive));

        disk.Leave();

        Assert.Equal(LinkLight.None, disk.Light);
        Assert.Null(board.Peek(LinkTopics.HoveredDrive));
    }

    [Fact]
    public void S24533_no_card_is_marked_for_what_another_points_at()
    {
        var board = new LinkBoard();
        var (disk, history, folder) = (Card(board, C), Card(board, C), Card(board, C));

        // Owner, 2026-12-28: "it should not really visually highlight anything".
        disk.Enter(wholeCard: true);
        Assert.Equal([LinkLight.Pointed, LinkLight.None, LinkLight.None], new[] { disk, history, folder }.Select(c => c.Light));

        // Touching cards: the next hears the pointer before the last lets go.
        history.Enter(wholeCard: true);
        disk.Leave();
        Assert.Equal([LinkLight.None, LinkLight.Pointed, LinkLight.None], new[] { disk, history, folder }.Select(c => c.Light));
        history.Leave();

        // A folder's header or path has its own hover: it says the drive and leaves the card.
        folder.Enter(wholeCard: false);
        Assert.Equal(C, board.Peek(LinkTopics.HoveredDrive));
        Assert.Equal(LinkLight.None, folder.Light);
    }

    [Fact]
    public void S11964_a_card_whose_drive_changes_under_the_pointer_publishes_the_new_one()
    {
        var board = new LinkBoard();
        var drive = Card(board, C);

        drive.Enter(wholeCard: true);
        drive.Ties = LinkTie.All([LinkTie.It(LinkTopics.HoveredDrive, D)]);

        Assert.Equal(D, board.Peek(LinkTopics.HoveredDrive));
        Assert.Equal(LinkLight.Pointed, drive.Light);
    }

    [Fact]
    public void S11952_a_card_of_no_drive_takes_no_part()
    {
        var board = new LinkBoard();
        var all = Card(board, null);

        all.Enter(wholeCard: true);

        Assert.Equal(LinkLight.None, all.Light);
        Assert.Null(board.Peek(LinkTopics.HoveredDrive));
    }
}
