using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20606] What still stands of a cut text, as the layout dump tells the size check.</summary>
public sealed class CutLettersTests
{
    /// <summary>Every letter 6 wide, the ellipsis too.</summary>
    private static double Six(string text) => text.Length * 6;

    [Theory]
    [InlineData(6 * 8, 7)]    // "Norther…"
    [InlineData((6 * 8) - 1, 6)]
    [InlineData(6 * 10, 8)]   // "Northern …" ends on the word: the space is no letter
    [InlineData(6, 0)]        // the ellipsis alone
    [InlineData(0, 0)]
    [InlineData(1000, 15)]    // room for all of it (the caller cut it by another rule)
    public void S20606_the_letters_before_the_ellipsis_are_the_most_that_fit_with_it(double room, int kept)
        => Assert.Equal(kept, CutLetters.Kept("Northern Lights", Six, room));

    [Fact]
    public void S20606_an_empty_text_keeps_nothing() => Assert.Equal(0, CutLetters.Kept(string.Empty, Six, 100));
}
