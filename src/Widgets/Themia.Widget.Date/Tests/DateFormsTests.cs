using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Date.Tests;

/// <summary>[S-20770] The date in every box: the day of the month always, its words as they fit.</summary>
public sealed class DateFormsTests
{
    private static readonly double[] Sides = [20, 24, 30, 40, 48, 60, 80, 100, 110, 160, 200, 240, 300, 400, 600, 800, 2000];

    private static readonly DateOnly Day = new(2026, 11, 17);

    public static TheoryData<DateWidgetStyle, Locale> Faces()
    {
        var data = new TheoryData<DateWidgetStyle, Locale>();
        foreach (var style in new[] { DateWidgetStyle.Long, DateWidgetStyle.Short, DateWidgetStyle.Numeric, DateWidgetStyle.Page })
        {
            foreach (var locale in new[] { Locale.En, Locale.De, Locale.Ja, Locale.Ta })
            {
                data.Add(style, locale);
            }
        }

        return data;
    }

    private static string Says(DateWidgetStyle style, double width, double height)
    {
        var form = DateForms.Fit(style, Locale.En, width, height).Form;
        var lead = form.Lead is { } number ? DateForms.Text(number.Part, Locale.En, Day) + " | " : "";
        return lead + string.Join(" / ", form.Rows.Select(r => DateForms.Text(r.Part, Locale.En, Day)));
    }

    [Theory]
    [InlineData(DateWidgetStyle.Long, 600, 20, "Tuesday, November 17")]
    [InlineData(DateWidgetStyle.Long, 20, 20, "17")]
    [InlineData(DateWidgetStyle.Short, 80, 20, "Tue, Nov 17")]
    [InlineData(DateWidgetStyle.Page, 60, 60, "17 / Nov")]
    [InlineData(DateWidgetStyle.Page, 60, 160, "Tue / 17 / Nov")]
    [InlineData(DateWidgetStyle.Page, 160, 60, "17 | Tuesday / November")]
    [InlineData(DateWidgetStyle.Page, 400, 400, "Tuesday / 17 / November")]
    [InlineData(DateWidgetStyle.Page, 800, 200, "17 | Tuesday / November")]
    [InlineData(DateWidgetStyle.Numeric, 20, 20, "17")]
    public void S20770_a_card_says_the_day_as_its_shape_holds_it(DateWidgetStyle style, double width, double height, string says)
        => Assert.Equal(says, Says(style, width, height));

    [Theory]
    [MemberData(nameof(Faces))]
    public void S20770_every_box_holds_its_form_legible_inside_its_insets_and_a_larger_one_never_says_less(DateWidgetStyle style, Locale locale)
    {
        foreach (var width in Sides)
        {
            foreach (var height in Sides)
            {
                var said = -1;
                for (var grown = 1.0; grown < 6; grown *= 1.3)
                {
                    var (w, h) = (width * grown, height * grown);
                    var fit = DateForms.Fit(style, locale, w, h);
                    var need = DateForms.Need(fit.Form, locale);
                    Assert.True((need.Width * fit.Scale) + (2 * fit.InsetX) <= w + 0.01 && (need.Height * fit.Scale) + (2 * fit.InsetY) <= h + 0.01, $"{style} {locale} {w}x{h}");
                    Assert.True(FormFit.Legible(need, fit.Scale), $"{style} {locale} {w}x{h}: {need.Text * fit.Scale}");
                    Assert.True(fit.Form.Detail >= said, $"{style} {locale} {w}x{h}: {fit.Form.Detail} after {said}");
                    said = fit.Form.Detail;
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Faces))]
    public void S20770_a_new_card_draws_its_style_whole_at_its_own_size(DateWidgetStyle style, Locale locale)
    {
        var natural = DateLayout.Sizing(new DateConfig { Style = style }, locale).Natural;
        var fit = DateForms.Fit(style, locale, natural.Width, natural.Height);
        Assert.Same(DateForms.Of(style, locale)[0], fit.Form);
        Assert.InRange(fit.Scale, 0.99, 1.06);
    }

    [Theory]
    [InlineData(Locale.En, "11/17", "2026")]
    [InlineData(Locale.De, "17.11.", null)]
    public void S20770_the_numeric_date_leaves_its_year_and_keeps_its_own_order(Locale locale, string day, string? year)
    {
        Assert.Equal(day, DateForms.Text(DatePart.NumericDay, locale, Day));
        if (year is not null)
        {
            Assert.EndsWith(DateForms.Text(DatePart.Year, locale, Day), year, StringComparison.Ordinal);
        }
    }
}
