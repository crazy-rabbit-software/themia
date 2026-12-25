using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// <c>Assert.True</c> and <c>Assert.False</c> for a sweep: the message is written only where the rule fails. xUnit's own take a finished string, so a
/// walk over thousands of boxes spent most of its time on messages nobody reads.
/// </summary>
internal static class Check
{
    public static void True(bool condition, [InterpolatedStringHandlerArgument(nameof(condition))] ref WhenFalse message)
    {
        if (!condition)
        {
            Assert.Fail(message.ToString());
        }
    }

    public static void False(bool condition, [InterpolatedStringHandlerArgument(nameof(condition))] ref WhenTrue message)
    {
        if (condition)
        {
            Assert.Fail(message.ToString());
        }
    }

    [InterpolatedStringHandler]
    public readonly ref struct WhenFalse
    {
        private readonly StringBuilder? _text;

        public WhenFalse(int literalLength, int formattedCount, bool condition, out bool shouldAppend)
        {
            shouldAppend = !condition;
            _text = shouldAppend ? new StringBuilder(literalLength + (formattedCount * 16)) : null;
        }

        public void AppendLiteral(string text) => _text!.Append(text);

        public void AppendFormatted<T>(T value) => _text!.Append(value);

        public void AppendFormatted<T>(T value, string format)
            where T : IFormattable => _text!.Append(value.ToString(format, CultureInfo.InvariantCulture));

        public override string ToString() => _text?.ToString() ?? string.Empty;
    }

    [InterpolatedStringHandler]
    public readonly ref struct WhenTrue
    {
        private readonly WhenFalse _text;

        public WhenTrue(int literalLength, int formattedCount, bool condition, out bool shouldAppend)
            => _text = new WhenFalse(literalLength, formattedCount, !condition, out shouldAppend);

        public void AppendLiteral(string text) => _text.AppendLiteral(text);

        public void AppendFormatted<T>(T value) => _text.AppendFormatted(value);

        public void AppendFormatted<T>(T value, string format)
            where T : IFormattable => _text.AppendFormatted(value, format);

        public override string ToString() => _text.ToString();
    }
}
