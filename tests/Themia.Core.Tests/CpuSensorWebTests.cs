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

    /// <summary>OpenHardwareMonitor's list, as its HttpServer writes it: no ids, no types, each value in words.</summary>
    private static string Open(string hardware, params (string Name, string Value)[] sensors)
        => $$"""{"id": 0, "Text": "Sensor", "Children": [{"id": 1, "Text": "PC", "Children": [{"id": 2, "Text": "Chip", "Children": [{"id": 3, "Text": "Temperatures", "Children": [{{string.Join(", ", sensors.Select(s => $$"""{"id": 4, "Text": "{{s.Name}}", "Children": [], "Min": "1.0 °C", "Value": "{{s.Value}}", "Max": "99.0 °C", "ImageURL": "images/transparent.png"}"""))}}], "Min": "", "Value": "", "Max": "", "ImageURL": "images_icon/temperature.png"}, {"id": 9, "Text": "Powers", "Children": [{"id": 10, "Text": "CPU Package", "Children": [], "Min": "1.0 W", "Value": "88.0 W", "Max": "99.0 W", "ImageURL": "images/transparent.png"}], "Min": "", "Value": "", "Max": "", "ImageURL": "images_icon/power.png"}], "Min": "", "Value": "", "Max": "", "ImageURL": "images_icon/{{hardware}}.png"}], "Min": "", "Value": "", "Max": "", "ImageURL": "images_icon/computer.png"}], "Min": "Min", "Value": "Value", "Max": "Max", "ImageURL": ""}""";

    [Fact]
    public void S24832_open_hardware_monitors_package_is_read_from_its_list_whatever_language_and_unit_it_shows()
    {
        Assert.Equal(45.5, CpuSensorWeb.Named(Open("cpu", ("CPU Core #1", "60.0 °C"), ("CPU Package", "45.5 °C"))));
        Assert.Equal(45.5, CpuSensorWeb.Named(Open("cpu", ("CPU Package", "45,5 °C"))));
        Assert.Equal(45, CpuSensorWeb.Named(Open("cpu", ("CPU Package", "113.0 °F")))!.Value, 6);

        // An older chip has its cores alone: the hottest.
        Assert.Equal(61, CpuSensorWeb.Named(Open("cpu", ("CPU Core #1", "58.0 °C"), ("CPU Core #2", "61.0 °C"))));
        Assert.Equal(52, CpuSensorWeb.Named(Open("cpu", ("Core #1 - #4", "52.0 °C"))));
    }

    [Fact]
    public void S24832_a_graphics_card_a_missing_value_and_the_other_programs_list_are_no_processors_temperature()
    {
        Assert.Null(CpuSensorWeb.Named(Open("nvidia", ("GPU Core", "70.0 °C"))));
        Assert.Null(CpuSensorWeb.Named(Open("cpu", ("CPU Package", "-"), ("CPU Core #1", "0.0 °C"))));
        Assert.Null(CpuSensorWeb.Named(Tree(Sensor("Core Average", "/intelcpu/0/temperature/8"))));
        Assert.Null(CpuSensorWeb.Named("<html></html>"));
        Assert.Null(CpuSensorWeb.Find(Open("cpu", ("CPU Package", "45.5 °C"))));
    }

    [Fact]
    public void S24830_an_answer_lasts_until_the_read_after_it_however_far_apart_they_are()
    {
        Assert.Equal(TimeSpan.FromSeconds(10), CpuSensorWeb.Fresh(TimeSpan.FromSeconds(1)));
        Assert.True(CpuSensorWeb.Fresh(TimeSpan.FromMinutes(1)) > TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void S24329_only_this_computer_is_asked()
    {
        Assert.True(CpuSensorWeb.All.IsLoopback);
        Assert.Equal("http://127.0.0.1:8085/Sensor?action=Get&id=%2Fintelcpu%2F0%2Ftemperature%2F9", CpuSensorWeb.Of("/intelcpu/0/temperature/9").AbsoluteUri);
    }
}
