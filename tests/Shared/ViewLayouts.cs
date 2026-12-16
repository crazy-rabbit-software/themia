using Xunit;

namespace Themia.Core.Model;

/// <summary>
/// [S-19600] The layouts of the tests' views: a test of a rule that works on what one surface shows hands it the view's
/// one layout. Shared by both test projects, in the model's namespace so every test of a view has it.
/// </summary>
internal static class ViewLayouts
{
    /// <summary>The view's layout, asserting it has exactly one: a test built on one layout says so.</summary>
    public static ViewLayout OnlyLayout(this ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return Assert.Single(view.Layouts);
    }
}
