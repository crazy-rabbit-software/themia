using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Cards;

/// <summary>[S-21008] A text of a card in its box.</summary>
public sealed record LevelText(GraphBox Box, FactValue Says, TypeStep Step, ColourRole Role, TextSide Across = TextSide.Start)
{
    /// <summary>Whether it takes a second line in its box.</summary>
    public bool Wraps { get; init; }
}

/// <summary>[S-21008] Along which edge of its box a text stands.</summary>
public enum TextSide
{
    Start,
    Centre,
    End,
}

/// <summary>How wide a text is on a step.</summary>
public delegate double TextWidth(string text, TypeStep step);
