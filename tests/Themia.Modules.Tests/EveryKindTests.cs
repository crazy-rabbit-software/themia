using System.Text.Json;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-44] A state with one widget of every kind, each with its default config, loads with no repair and writes back as it was read.</summary>
public sealed class EveryKindTests
{
    [Fact]
    public void S44_a_state_with_every_kinds_default_config_loads_without_a_repair()
    {
        var parsed = StateDocument.Parse(EveryKind.Bare);

        Assert.NotNull(parsed.State);
        Assert.Empty(parsed.Repairs);
        Assert.Equal(ModuleCatalog.Widgets.Select(w => w.Id), Assert.Single(parsed.State.Views).Widgets.Select(w => w.Kind));
    }

    [Fact]
    public void S44_a_state_with_every_kinds_default_config_writes_back_unchanged()
        => Assert.Equal(EveryKind.Json, JsonSerializer.Serialize(StateDocument.Parse(EveryKind.Json).State!, StateJson.AppState));
}
