using Themia.Core.Links;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-11950] [S-11962] [S-11964] A whole card that is one drive (`LinkCardState`, what `LinkCard` draws): the card under
/// the pointer shows its hover, every other card of that drive on the view echoes it, a card of another drive does
/// not, and a card that let go of a hover it took over from another is lit by nothing.
/// </summary>
public sealed class ViewLinksCardTests
{
    private static readonly DriveLink C = new("C:");
    private static readonly DriveLink D = new("D:");

    private static LinkCardState Card(LinkBoard board, DriveLink? drive)
    {
        var member = board.Join();
        return new LinkCardState(member.Elsewhere, member.Point, picked: member.Picked) { Ties = LinkTie.All([LinkTie.It(LinkTopics.HoveredDrive, drive)]) };
    }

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
    public void S11950_every_other_card_of_the_drive_echoes_it_and_another_drive_does_not()
    {
        var board = new LinkBoard();
        var disk = Card(board, C);
        var history = Card(board, C);
        var facts = Card(board, C);
        var other = Card(board, D);

        disk.Enter(wholeCard: true);

        Assert.Equal(LinkLight.Pointed, disk.Light);
        Assert.Equal(LinkLight.Meant, history.Light);
        Assert.Equal(LinkLight.Meant, facts.Light);
        Assert.Equal(LinkLight.None, other.Light);

        disk.Leave();

        Assert.All(new[] { disk, history, facts, other }, card => Assert.Equal(LinkLight.None, card.Light));
    }

    [Fact]
    public void S11954_a_part_of_the_card_publishes_without_lighting_the_card_under_its_own_pointer()
    {
        // A folder's header or path: it has its own hover; the drive card beside it echoes.
        var board = new LinkBoard();
        var folder = Card(board, C);
        var drive = Card(board, C);

        folder.Enter(wholeCard: false);

        Assert.Equal(LinkLight.None, folder.Light);
        Assert.Equal(LinkLight.Meant, drive.Light);
    }

    [Fact]
    public void S11964_moving_from_card_to_card_leaves_nothing_lit()
    {
        var board = new LinkBoard();
        var disk = Card(board, C);
        var history = Card(board, C);

        // Touching cards: the next one hears the pointer before the last lets go, so it sets the same drive again and
        // owns the hover without anyone hearing a change; the late leave of the first is not its to clear.
        disk.Enter(wholeCard: true);
        history.Enter(wholeCard: true);
        disk.Leave();

        Assert.Equal(LinkLight.Pointed, history.Light);
        Assert.Equal(LinkLight.Meant, disk.Light);

        history.Leave();

        // The card that let go never hears its own clear: lit from a remembered value it stayed lit (the stuck echo).
        Assert.Equal(LinkLight.None, history.Light);
        Assert.Equal(LinkLight.None, disk.Light);
    }

    [Fact]
    public void S11964_a_card_whose_drive_changes_under_the_pointer_publishes_the_new_one()
    {
        var board = new LinkBoard();
        var drive = Card(board, C);
        var other = Card(board, D);

        drive.Enter(wholeCard: true);
        drive.Ties = LinkTie.All([LinkTie.It(LinkTopics.HoveredDrive, D)]);

        Assert.Equal(D, board.Peek(LinkTopics.HoveredDrive));
        Assert.Equal(LinkLight.Meant, other.Light);
        Assert.Equal(LinkLight.Pointed, drive.Light);
    }

    [Fact]
    public void S11952_a_card_of_no_drive_takes_no_part()
    {
        var board = new LinkBoard();
        var all = Card(board, null);
        var disk = Card(board, C);

        all.Enter(wholeCard: true);

        Assert.Equal(LinkLight.None, all.Light);
        Assert.Null(board.Peek(LinkTopics.HoveredDrive));
        Assert.Equal(LinkLight.None, disk.Light);
    }

    [Fact]
    public void S11908_a_quiet_board_lights_no_echo()
    {
        var board = new LinkBoard { Quiet = true };
        var disk = Card(board, C);
        var history = Card(board, C);

        disk.Enter(wholeCard: true);

        Assert.Equal(LinkLight.None, history.Light);
    }

    [Fact]
    public void S24540_a_mark_that_would_stand_on_every_card_of_a_place_is_none()
    {
        var board = new LinkBoard();
        var (home, away) = (new PlaceLink("47.38,8.54"), new PlaceLink("51.51,-0.13"));
        var now = Placed(board, home);
        var air = Placed(board, home);

        now.Enter(wholeCard: true);
        Assert.Equal(LinkLight.None, air.Light);

        // A card of another place on the desktop: which of them are the pointed one's says something.
        var other = Placed(board, away);
        Assert.Equal(LinkLight.Meant, air.Light);
        Assert.Equal(LinkLight.None, other.Light);
    }

    private static LinkCardState Placed(LinkBoard board, PlaceLink place)
    {
        var member = board.Join();
        member.Offers(LinkTopicId.HoveredPlace, place);
        return new LinkCardState(member.Elsewhere, member.Point, member.Tells) { Ties = LinkTie.All([LinkTie.It(LinkTopics.HoveredPlace, place)]) };
    }

    [Fact]
    public void S24533_a_card_that_is_the_picked_day_is_marked_and_one_that_only_goes_with_it_is_not()
    {
        var board = new LinkBoard();
        var day = new DateLink(new DateOnly(2026, 12, 26));
        var member = board.Join();
        var date = new LinkCardState(member.Elsewhere, member.Point, picked: member.Picked) { Ties = LinkTie.All([LinkTie.It(LinkTopics.HoveredDate, day)]) };
        var weather = new LinkCardState(member.Elsewhere, member.Point, picked: member.Picked) { Ties = LinkTie.All([LinkTie.With(LinkTopics.HoveredDate, day)]) };

        board.Join().Set(LinkTopics.SelectedDate, day);

        Assert.Equal(LinkLight.Meant, date.Light);
        Assert.Equal(LinkLight.None, weather.Light);
    }

    [Fact]
    public void S24530_a_card_that_goes_with_a_day_is_marked_for_it_and_points_at_no_day_itself()
    {
        var board = new LinkBoard();
        var day = new DateLink(new DateOnly(2026, 12, 26));
        var member = board.Join();
        var weather = new LinkCardState(member.Elsewhere, member.Point)
        {
            Ties = LinkTie.All([LinkTie.It(LinkTopics.HoveredPlace, new PlaceLink("47.38,8.54")), LinkTie.With(LinkTopics.HoveredDate, day)]),
        };
        var calendar = board.Join();

        calendar.Point(LinkTie.All([LinkTie.It(LinkTopics.HoveredDate, day)]));
        Assert.Equal(LinkLight.Meant, weather.Light);

        weather.Enter(wholeCard: true);
        Assert.Null(board.Peek(LinkTopics.HoveredDate));
        Assert.NotNull(board.Peek(LinkTopics.HoveredPlace));
    }
}
