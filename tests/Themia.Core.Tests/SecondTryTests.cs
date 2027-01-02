using System.Runtime.InteropServices;
using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-25165] A menu Windows refuses to open is tried once more on the next frame and then left; nothing it throws gets out.</summary>
public sealed class SecondTryTests
{
    private readonly List<string> _said = [];

    private Action? _frame;

    private int _tries;

    private bool Open(int refusals) => SecondTry.Run(
        () =>
        {
            if (++_tries <= refusals)
            {
                throw new COMException("Unspecified error", unchecked((int)0x80004005));
            }
        },
        then => _frame = then,
        (_, last) => _said.Add(last ? "last" : "again"),
        () => _said.Add("gave up"));

    [Fact]
    public void S25165_what_opens_at_once_is_not_tried_again()
    {
        Assert.True(Open(refusals: 0));
        Assert.Null(_frame);
        Assert.Empty(_said);
    }

    [Fact]
    public void S25165_a_refused_one_opens_on_the_next_frame()
    {
        Assert.False(Open(refusals: 1));
        Assert.Equal(1, _tries);
        _frame!();
        Assert.Equal(2, _tries);
        Assert.Equal(["again"], _said);
    }

    [Fact]
    public void S25165_refused_twice_it_is_given_up_once_and_throws_nothing()
    {
        Assert.False(Open(refusals: 9));
        _frame!();
        Assert.Equal(2, _tries);
        Assert.Equal(["again", "last", "gave up"], _said);
    }
}
