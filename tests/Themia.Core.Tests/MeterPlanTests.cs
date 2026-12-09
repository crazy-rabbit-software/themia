using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-6300] The meters' shared rules: the pressure's role, the reading's split.
/// </summary>
public sealed class MeterPlanTests
{
    [Theory]
    [InlineData(MeterPressure.Normal, ColourRole.Accent)]
    [InlineData(MeterPressure.Healthy, ColourRole.Accent)]
    [InlineData(MeterPressure.Elevated, ColourRole.Caution)]
    [InlineData(MeterPressure.Critical, ColourRole.Critical)]
    public void S1123_a_pressure_is_the_accent_until_elevated_and_never_green(MeterPressure pressure, ColourRole role)
    {
        Assert.Equal(role, MeterPlan.Role(pressure, absent: false));
        Assert.Equal(ColourRole.TextDisabled, MeterPlan.Role(pressure, absent: true));
    }

    [Theory]
    [InlineData("62%", "62", "%")]
    [InlineData("42 %", "42", " %")]
    [InlineData("4,48 GHz", "4,48", " GHz")]
    [InlineData("٤٢٪", "٤٢", "٪")]
    [InlineData("2.4 MB/s", "2.4", " MB/s")]
    [InlineData("--", "--", "")]
    [InlineData("1 234 ms", "1 234 ms", "")]
    [InlineData("%42", "%42", "")]
    public void S3860_a_reading_splits_into_its_figure_and_its_unit_with_the_space(string text, string value, string unit)
    {
        var split = ReadoutRules.Split(text);
        Assert.Equal(value, split.Value);
        Assert.Equal(unit, split.Unit);
    }
}
