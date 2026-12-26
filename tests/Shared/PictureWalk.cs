using Themia.Core.Tests;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Sdk.Readings.Tests;

/// <summary>[S-22690] Walks a picture over every size a card's body can have: every mark stands whole in the field, and no two that are drawn stand over each other.</summary>
internal static class PictureWalk
{
    private static readonly double[] Lengths = [8, 14, 22, 40, 54, 78, 90, 126, 180, 199, 200, 216, 276, 316, 500, 900];

    public static void Every(MeterFacts facts, string what, bool over = false)
    {
        var picture = facts.Picture as MeterMarks;
        Assert.NotNull(picture);
        foreach (var width in Lengths)
        {
            foreach (var height in Lengths)
            {
                var marks = picture.Lay(width, height);
                Assert.NotEmpty(marks);
                foreach (var mark in marks)
                {
                    var box = mark.Box;
                    Check.True(box is { Width: > 0, Height: > 0, X: >= -0.01, Y: >= -0.01 } && box.X + box.Width <= width + 0.01 && box.Y + box.Height <= height + 0.01, $"{what} {width}x{height}: {mark}");
                }

                if (!over)
                {
                    var drawn = marks.Where(m => m is MeterFill or MeterIcon or MeterName).Select(m => m.Box).OrderBy(b => b.X).ToList();
                    for (var i = 0; i < drawn.Count; i++)
                    {
                        // From left to right: the first that begins past this one is over none of it, nor is any after.
                        for (var j = i + 1; j < drawn.Count && drawn[j].X + 0.01 < drawn[i].X + drawn[i].Width; j++)
                        {
                            var (a, b) = (drawn[i], drawn[j]);
                            Check.False(a.X + 0.01 < b.X + b.Width && a.Y + 0.01 < b.Y + b.Height && b.Y + 0.01 < a.Y + a.Height, $"{what} {width}x{height}: {a} over {b}");
                        }
                    }
                }
            }
        }
    }
}
