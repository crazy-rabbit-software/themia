using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24329] LibreHardwareMonitor's web answers, as its HttpServer writes them.</summary>
public sealed class CpuSensorWebTests
{
    private static string Sensor(string text, string id, string type = "Temperature")
        => $$"""{"id":9,"Text":"{{text}}","Min":"30,0 °C","Value":"113,0 °F","Max":"60,0 °C","SensorId":"{{id}}","Type":"{{type}}","RawValue":45,"ImageURL":"","Children":[]}""";

    private static string Tree(params string[] sensors)
        => $$"""{"id":0,"Version":"0.9.6","Text":"Sensor","Children":[{"id":1,"Text":"PC","Children":[{"id":2,"Text":"CPU","HardwareId":"/intelcpu/0","Children":[{"id":3,"Text":"Temperatures","Children":[{{string.Join(',', sensors)}}]}]}]}]}""";

    [Fact]
    public void S24329_the_package_is_found_before_the_hottest_core()
        => Assert.Equal("/intelcpu/0/temperature/9", CpuSensorWeb.Find(Tree(
            Sensor("P-Core #1", "/intelcpu/0/temperature/0"),
            Sensor("Core Max", "/intelcpu/0/temperature/7"),
            Sensor("CPU Package", "/intelcpu/0/power/0", "Power"),
            Sensor("CPU Package", "/intelcpu/0/temperature/9"))));

    [Theory]
    [InlineData("Core (Tctl/Tdie)")]
    [InlineData("Core (Tdie)")]
    [InlineData("Core (Tctl)")]
    [InlineData("CPU Cores")]
    public void S24329_every_amd_generations_name_is_known(string name)
        => Assert.Equal("/amdcpu/0/temperature/2", CpuSensorWeb.Find(Tree(Sensor(name, "/amdcpu/0/temperature/2"))));

    [Fact]
    public void S24329_a_boards_or_graphics_cards_sensor_is_not_the_processors()
        => Assert.Null(CpuSensorWeb.Find(Tree(
            Sensor("CPU Package", "/lpc/nct6798d/0/temperature/0"),
            Sensor("GPU Core", "/gpu-nvidia/0/temperature/0"),
            Sensor("Core Average", "/intelcpu/0/temperature/8"))));

    [Theory]
    [InlineData("")]
    [InlineData("<html>another program's page</html>")]
    [InlineData("[]")]
    [InlineData("{\"Children\":5}")]
    [InlineData("{\"Children\":[null,3,{\"Type\":4,\"SensorId\":{}}]}")]
    public void S24329_another_programs_answer_on_the_port_is_no_sensor(string body)
    {
        Assert.Null(CpuSensorWeb.Find(body));
        Assert.Null(CpuSensorWeb.Celsius(body));
    }

    [Theory]
    [InlineData("""{"result":"ok","value":45.5,"min":30,"max":60,"format":"{0:F1} °C"}""", 45.5)]
    [InlineData("""{"result":"ok","value":null,"min":null,"max":null,"format":"{0:F1} °C"}""", null)]
    [InlineData("""{"result":"fail","message":"Unknown id"}""", null)]
    [InlineData("""{"result":"ok","value":"NaN"}""", null)]
    [InlineData("""{"result":"ok","value":0}""", null)]
    [InlineData("""{"result":"ok","value":900}""", null)]
    public void S24329_one_sensors_answer_is_its_celsius_or_nothing(string body, double? expected)
        => Assert.Equal(expected, CpuSensorWeb.Celsius(body));

    [Fact]
    public void S24329_only_this_computer_is_asked()
    {
        Assert.True(CpuSensorWeb.All.IsLoopback);
        Assert.Equal("http://127.0.0.1:8085/Sensor?action=Get&id=%2Fintelcpu%2F0%2Ftemperature%2F9", CpuSensorWeb.Of("/intelcpu/0/temperature/9").AbsoluteUri);
    }
}
