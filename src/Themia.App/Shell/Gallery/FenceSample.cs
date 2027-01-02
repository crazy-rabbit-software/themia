using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-25005] [S-25007] The desktop a render's fence page asks: a few icons match, and two more fences want some of them.</summary>
internal sealed class FenceSample : IFenceSorting
{
    /// <summary>A fence with every kind of further rule.</summary>
    public const string Ruled = """
        {
          "name": "Work",
          "rules": {
            "types": ["Documents"],
            "combine": "All",
            "more": [
              { "kind": "Name", "test": "StartsWith", "text": "Northwind" },
              { "kind": "Size", "test": "Larger", "amount": 10485760 },
              { "kind": "Changed", "test": "Newer", "amount": 30, "not": true },
              { "kind": "Target", "test": "StartsWith", "text": "steam://", "not": true }
            ]
          }
        }
        """;

    // The lines a render clicks, by their keys: the same in every language.
    public const string More = "moreRules";
    public const string Several = "fenceOrder";
    public const string NameRule = "at0";
    public const string SizeRule = "at1";
    public const string DateRule = "at2";

    public (int Matching, int Loose) Count(IHoldsDesktopItems fence) => (12, 5);

    public IReadOnlyList<IHoldsDesktopItems> Order(IHoldsDesktopItems fence)
    {
        IHoldsDesktopItems Other(string name, FenceFileType type)
        {
            var other = (IHoldsDesktopItems)((WidgetConfig)fence).Clone();
            other.Name = name;
            (other.Rules.Types, other.Rules.Combine, other.Rules.More) = ([type], FenceCombine.Any, []);
            return other;
        }

        return [Other("Photos", FenceFileType.Images), fence, Other("Programs", FenceFileType.Shortcuts)];
    }

    public void Reorder(IHoldsDesktopItems fence, int from, int to)
    {
    }

    public void SortNow(IHoldsDesktopItems fence)
    {
    }

    public IDisposable Watch(Action read) => new Nothing();

    private sealed class Nothing : IDisposable
    {
        public void Dispose()
        {
        }
    }
}
