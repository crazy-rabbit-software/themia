using Themia.Core.Diagnostics;
using Themia.Core.SystemData;
using Themia.Core.Widgets;

namespace Themia.App.Services.SystemData;

internal sealed partial class ThisPc
{
    /// <summary>
    /// [S-22610] Each logical processor's load, for a CPU widget that shows the processors: one PDH query
    /// (<c>\Processor Information(*)\% Processor Time</c>), open while such a widget watches it ([S-2505]) and read once a tick for all of them
    /// ([S-2501]). Empty when Windows has no such counter: the widget then draws the whole's graph.
    /// </summary>
    private sealed class CpuCoresSource : HubSource<IReadOnlyList<double>>
    {
        private const string CoresScope = "cpu-cores";

        private PdhQuery? _query;
        private PdhCounter? _counter;

        /// <summary>[S-24895] The processors seen, whose graphs keep their places.</summary>
        private readonly SortedSet<(int Group, int Number)> _known = [];

        public override void Open()
        {
            _query = PdhQuery.Open(CoresScope);
            if (_query is null)
            {
                // Logged by Open; every read is then empty.
                return;
            }

            _counter = _query.Add(@"\Processor Information(*)\% Processor Time");
            if (_counter is null)
            {
                Log.Warn(CoresScope, "this machine reports no per-processor counter; the graph is of the whole");
            }

            // A rate counter needs a first collection to have something to rate against.
            _query.Collect();
        }

        public override IReadOnlyList<double> Read()
        {
            if (_query is not { } query || _counter is not { } counter)
            {
                return [];
            }

            query.Collect();
            return CpuCoreRules.Loads(query.Loads(counter), _known);
        }

        public override void Close()
        {
            _query?.Dispose();
            _query = null;
            _counter = null;
        }
    }
}
