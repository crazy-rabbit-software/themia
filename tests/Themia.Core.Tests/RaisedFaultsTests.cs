using System.Runtime.InteropServices;
using Themia.Core.Diagnostics;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-23530] The log line of an unhandled exception says where it came from.</summary>
public sealed class RaisedFaultsTests
{
    private const int Unexpected = unchecked((int)0x8000FFFF);

    [Fact]
    public void S23530_an_exception_without_a_stack_says_where_its_number_was_last_raised()
    {
        // The one in the log of 2026-12-24: "COMException 0x8000FFFF" and nothing else.
        var faults = new RaisedFaults();
        faults.Raised(new COMException("Catastrophic failure", Unexpected), () => "   at Old()");
        faults.Raised(new COMException("Catastrophic failure", Unexpected), () => "   at Themia.App.Shell.WidgetCard.Lift()");
        faults.Raised(new COMException("Another", unchecked((int)0x80004005)), () => "   at Elsewhere()");

        var said = faults.Describe(new COMException("Catastrophic failure", Unexpected), "Catastrophic failure\r\n");
        Assert.Contains("0x8000FFFF", said, StringComparison.Ordinal);
        Assert.Contains("WidgetCard.Lift", said, StringComparison.Ordinal);
        Assert.DoesNotContain("Old()", said, StringComparison.Ordinal);
        Assert.DoesNotContain("Elsewhere", said, StringComparison.Ordinal);
    }

    [Fact]
    public void S23530_one_of_the_frameworks_own_says_so_with_its_words()
    {
        var said = new RaisedFaults().Describe(new COMException(string.Empty, Unexpected), "Layout cycle detected.");
        Assert.Contains("Layout cycle detected.", said, StringComparison.Ordinal);
        Assert.Contains("the UI framework's own", said, StringComparison.Ordinal);
    }

    [Fact]
    public void S23530_one_with_its_stack_needs_no_other()
    {
        var faults = new RaisedFaults();
        try
        {
            throw new COMException("x", Unexpected);
        }
        catch (COMException ex)
        {
            faults.Raised(ex, () => "   at Elsewhere()");
            Assert.DoesNotContain("Elsewhere", faults.Describe(ex, null), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void S23530_what_a_fault_raises_while_it_is_noted_neither_loops_nor_escapes()
    {
        var faults = new RaisedFaults();
        faults.Raised(new COMException("x", Unexpected), () =>
        {
            faults.Raised(new COMException("inner", Unexpected), () => "   at Inner()");
            throw new InvalidOperationException();
        });
        Assert.DoesNotContain("Inner", faults.Describe(new COMException("x", Unexpected), null), StringComparison.Ordinal);

        // Any other exception is not kept: it keeps its own stack.
        faults.Raised(new IOException("disk"), () => throw new InvalidOperationException("never asked"));
    }
}
