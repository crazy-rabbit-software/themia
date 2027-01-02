using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24959] Find icon: what it lists, what typed words find, when letters typed on the desktop open it, and the scroll that shows an icon of a fence.</summary>
public sealed class DesktopFindTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private static AppState State()
    {
        var state = new AppState();
        foreach (var (id, names) in new[] { ("home", new[] { "Budget 2027.xlsx", "zoo.txt" }), ("work", ["Annual budget.docx", "gone.txt", "Plan.docx"]) })
        {
            var view = ViewState.Create(id, GridGeometry.GridDims(new ScreenMetrics(1000, 800)));
            view.Id = id;
            foreach (var name in names)
            {
                view.Add(new WidgetInstance { Id = id + name, Config = new DeskIconFake { Item = Desk + name }, Rect = new FracRect(0.1, 0.1, 0.09, 0.125) });
            }

            state.Views.Add(view);
        }

        return state;
    }

    private static IReadOnlyList<DesktopFound> All() => DesktopFind.All(State(), c => c.Item.EndsWith("gone.txt", StringComparison.Ordinal) ? null : DesktopItemKeys.FallbackName(c.Item));

    [Fact]
    public void S24959_it_lists_the_icons_of_every_view_by_name_but_none_the_desktop_has_no_name_for()
        => Assert.Equal([("Annual budget.docx", "work"), ("Budget 2027.xlsx", "home"), ("Plan.docx", "work"), ("zoo.txt", "home")], All().Select(f => (f.Name, f.View.Id)));

    [Theory]
    [InlineData("", "TTTT.", 0)]
    [InlineData("budget", "TT...", 0)]
    [InlineData("2027 BUD", ".T...", 1)]
    [InlineData("plan", "..T..", 2)]
    [InlineData("nothing", "....T", -1)]
    public void S24959_every_word_typed_is_in_the_name_and_with_none_found_the_last_line_says_so(string typed, string kept, int first)
    {
        Assert.Equal(kept, string.Concat(DesktopFind.Kept(All(), typed).Select(k => k ? 'T' : '.')));
        Assert.Equal(first, DesktopFind.First(All(), typed));
    }

    [Theory]
    [InlineData("pl", true)]
    [InlineData("PL", true)]
    [InlineData("zo", false)]
    [InlineData("budget", false)]
    [InlineData("", false)]
    public void S24959_letters_open_it_only_where_an_icon_of_a_view_out_of_sight_starts_with_them(string typed, bool opens)
        => Assert.Equal(opens, DesktopFind.Elsewhere(All(), typed, new HashSet<string>(["home"])));

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(0, 5, 0)]
    [InlineData(0, 6, 1)]
    [InlineData(0, 11, 2)]
    [InlineData(2, 1, 0)]
    [InlineData(2, 7, 2)]
    [InlineData(2, -1, 2)]
    public void S24959_a_fence_scrolls_the_least_way_that_shows_the_icon(int scroll, int index, int expected)
    {
        // Three columns, two rows.
        var body = new FenceGrid.Layout(0, 0, 0.3, 0.2, 0.1, 0.1, scroll);

        Assert.Equal((3, 2), (body.Columns, body.Rows));
        Assert.Equal(expected, body.Reveal(index));
        if (index >= 0)
        {
            Assert.True((body with { Scroll = body.Reveal(index) }).Shows(index));
        }
    }
}
