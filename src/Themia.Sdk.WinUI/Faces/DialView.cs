using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.Core.Localization;
using Themia.Sdk.Faces;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Faces;

/// <summary>[S-21478] A dial drawn from its plan (<see cref="DialPlan"/>). It is built anew only for another side, language or second hand: a tick turns the hands.</summary>
public sealed partial class DialView : Canvas
{
    private (double Side, bool Seconds, Locale Locale)? _built;
    private RotateTransform _hour = new();
    private RotateTransform _minute = new();
    private RotateTransform _second = new();

    public DialView()
    {
        // A dial runs clockwise in every language.
        FlowDirection = FlowDirection.LeftToRight;
    }

    /// <summary>The dial of <paramref name="side"/>, with its second hand where <paramref name="seconds"/>.</summary>
    public void Lay(double side, bool seconds, Locale locale)
    {
        if (_built == (side, seconds, locale))
        {
            return;
        }

        _built = (side, seconds, locale);
        Build(DialPlan.Of(side), seconds, locale);
    }

    /// <summary>Turn the hands to these angles, in degrees from twelve.</summary>
    public void Turn(double hour, double minute, double second)
    {
        _hour.Angle = hour;
        _minute.Angle = minute;
        _second.Angle = second;
    }

    private void Build(DialPlan plan, bool seconds, Locale locale)
    {
        Children.Clear();
        Width = plan.Side;
        Height = plan.Side;
        Children.Add(new Ellipse { Width = plan.Side, Height = plan.Side, Stroke = Family.Brush(plan.RimRole), StrokeThickness = plan.Rim });
        foreach (var mark in plan.Marks)
        {
            Children.Add(new Line { X1 = mark.X1, Y1 = mark.Y1, X2 = mark.X2, Y2 = mark.Y2, Stroke = Family.Brush(mark.Role), StrokeThickness = mark.Stroke });
        }

        var step = FamilyType.Body;
        foreach (var numeral in plan.Numerals)
        {
            var text = Family.Text(step, ColourRole.TextSecondary, LocaleFormat.Integer(locale, numeral.Hour));
            text.Width = step.LineHeight * 2;
            text.TextAlignment = TextAlignment.Center;
            SetLeft(text, numeral.X - step.LineHeight);
            SetTop(text, numeral.Y - (step.LineHeight / 2));
            Children.Add(text);
        }

        // Fresh transforms each time: a transform with two owners is a rotation applied twice.
        (_hour, _minute, _second) = (new(), new(), new());
        var centre = plan.Side / 2;
        Hand(plan.Hour, ColourRole.TextPrimary, _hour, centre);
        Hand(plan.Minute, ColourRole.TextPrimary, _minute, centre);
        if (seconds)
        {
            Hand(plan.Second, ColourRole.Accent, _second, centre);
        }

        var hub = new Ellipse { Width = plan.Hub, Height = plan.Hub, Fill = Family.Brush(seconds ? ColourRole.Accent : ColourRole.TextPrimary) };
        SetLeft(hub, centre - (plan.Hub / 2));
        SetTop(hub, centre - (plan.Hub / 2));
        Children.Add(hub);
    }

    /// <summary>A round bar standing up from the middle, turned about it.</summary>
    private void Hand(DialHand hand, ColourRole role, RotateTransform turn, double centre)
    {
        var height = hand.Reach + hand.Tail;
        var bar = new Rectangle
        {
            Width = hand.Width,
            Height = height,
            RadiusX = hand.Round,
            RadiusY = hand.Round,
            Fill = Family.Brush(role),
            RenderTransformOrigin = new Point(0.5, hand.Reach / height),
            RenderTransform = turn,
        };
        SetLeft(bar, centre - (hand.Width / 2));
        SetTop(bar, centre - hand.Reach);
        Children.Add(bar);
    }
}
