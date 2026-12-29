using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24771] Where Windows says an icon is.</summary>
public sealed class IconLocationTests
{
    [Theory]
    [InlineData(@"%SystemRoot%\System32\imageres.dll,-55", @"%SystemRoot%\System32\imageres.dll", -55)]
    [InlineData(@"C:\a b\bin.icl, 3 ", @"C:\a b\bin.icl", 3)]
    [InlineData(@"""C:\Icons\one, two.ico""", @"C:\Icons\one, two.ico", 0)]
    [InlineData(@"C:\Icons\full.ico", @"C:\Icons\full.ico", 0)]
    public void S24771_a_file_and_the_icon_in_it(string value, string file, int index)
        => Assert.Equal(new IconLocation(file, index), IconLocation.Parse(value));

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData(",-55")]
    [InlineData("\"\"")]
    public void S24771_no_file_is_no_icon(string? value) => Assert.Null(IconLocation.Parse(value));
}
