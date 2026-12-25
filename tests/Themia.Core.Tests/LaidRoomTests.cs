using System.Text.RegularExpressions;
using Themia.Sdk.Items;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-23860] A panel lays its parts in one box, in its measure and its arrange.</summary>
public sealed class LaidRoomTests
{
    /// <summary>Before, the lines of a day's calendar 224 wide and arranged 225.71 were measured in the one and the other in turns until Windows gave the window up.</summary>
    [Fact]
    public void S23860_after_an_arrange_the_same_question_is_measured_in_the_arranged_box()
    {
        var room = new LaidRoom();
        Assert.Equal((224, 300), room.Measured(224, 300));
        room.Arranged(225.714, 300.571);
        for (var pass = 0; pass < 3; pass++)
        {
            Assert.Equal((225.714, 300.571), room.Measured(224, 300));
            room.Arranged(225.714, 300.571);
        }

        Assert.Equal((225.714, 300.571), room.Measured(225, 300)); // the rounding alone
        Assert.Equal((180, 300), room.Measured(180, 300)); // another size is measured as it is
        room.Arranged(200, 300);
        Assert.Equal((200, 300), room.Measured(180, 300)); // given more than it was asked in, however much
        Assert.Equal((89.714, 0), room.Measured(89.714, 0));
        room.Arranged(90.857, 0);
        Assert.Equal((90.857, 0), room.Measured(89.714, 0)); // no height left for it
    }

    /// <summary>A panel that measures its children again in its arrange is one that can go round without end: each says how it does not.</summary>
    [Fact]
    public void S23860_a_panel_that_measures_in_its_arrange_measures_in_the_same_box_before()
    {
        var open = new List<string>();
        foreach (var file in RepoFiles.CSharp(RepoFiles.Src))
        {
            var code = File.ReadAllText(file);
            foreach (Match arrange in Regex.Matches(code, @"^( *)protected override (?:Windows\.Foundation\.)?Size ArrangeOverride.*?^\1\}", RegexOptions.Multiline | RegexOptions.Singleline))
            {
                if (arrange.Value.Contains(".Measure(", StringComparison.Ordinal) && !code.Contains("[S-23860]", StringComparison.Ordinal))
                {
                    open.Add(Path.GetFileName(file));
                }
            }
        }

        Assert.Empty(open);
    }
}
