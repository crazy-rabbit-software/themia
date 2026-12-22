using System.Text.Json.Serialization;
using Themia.Core.Sync;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// Settings shared by the two weather widgets: where. The unit and the cadence are every widget's
/// ([S-3770], [S-3780]), not one widget's.
/// <para>
/// The place is stored as <b>coordinates plus the name they resolved to</b>, not as the text the
/// user typed. Re-geocoding a free-text place on every refresh would mean two requests instead of
/// one, and a widget whose location silently moves when the geocoder changes its mind about
/// "Springfield". The typed query is not kept at all ([S-2846]): half a word is not a place.
/// </para>
/// </summary>
public abstract class WeatherConfig : WidgetConfig, IPlaced
{
    /// <summary>Degrees north, or null when no location has been chosen. Zero is a real latitude.</summary>
    public double? Latitude { get; set; }

    /// <summary>Degrees east, or null when no location has been chosen. Zero is a real longitude.</summary>
    public double? Longitude { get; set; }

    /// <summary>The chosen place's label ([S-2842]), e.g. "Zürich, Zurich, Switzerland".</summary>
    public string LocationName { get; set; } = string.Empty;

    /// <summary>[S-11752] The place's name under the shape every widget about a place shares.</summary>
    string IPlaced.PlaceName
    {
        get => LocationName;
        set => LocationName = value ?? string.Empty;
    }

    /// <summary>[S-20393] Whose data it shows, as its page credits it.</summary>
    [JsonIgnore]
    public virtual string DataSource => "Open-Meteo";

    /// <summary>[S-2850] The place is the device's, from Windows' location; the chosen one is kept for when this goes off.</summary>
    public bool UseDeviceLocation { get; set; }

    /// <summary>
    /// [S-728] [S-2260] The header's label for the chosen place, beside the widget's name: the city, the
    /// first part of the name the geocoder gave ("Zürich" of "Zürich, Zurich, Switzerland"), not the
    /// text that was typed to find it, which is as often "zurich" or "zuerich". Null until a place has
    /// been picked, and once it is cleared ([S-2848]): then there is no label.
    /// </summary>
    [JsonIgnore]
    public string? PlaceLabel => Themia.Sdk.Kit.LineRules.About(LocationName.Split(',', 2)[0]);

    /// <summary>
    /// Whether a location has actually been chosen.
    /// <para>
    /// A null test, not a truthiness test: latitude 0 is the equator and longitude 0 is the prime
    /// meridian, and a widget pointed at Accra must not read as unconfigured.
    /// </para>
    /// </summary>
    [JsonIgnore]
    public bool HasLocation => Latitude is { } lat
        && Longitude is { } lon
        && double.IsFinite(lat)
        && double.IsFinite(lon);

    /// <summary>[S-2848] No place: the widget waits for setup again, and asks for nothing.</summary>
    public void ClearLocation()
    {
        Latitude = null;
        Longitude = null;
        LocationName = string.Empty;
        UseDeviceLocation = false;
    }

    /// <summary>[S-2853] A copy at the device's position, named <paramref name="name"/> (the header's "My location").</summary>
    public WidgetConfig AtDevice(double? latitude, double? longitude, string name)
    {
        var copy = (WeatherConfig)Clone();
        copy.Latitude = latitude;
        copy.Longitude = longitude;
        copy.LocationName = latitude is null ? string.Empty : name;
        return copy;
    }

    /// <summary>
    /// [S-5101] [S-5121] Whether it reads the weather feed itself (the two weather widgets); its
    /// siblings on the same place (rain, air quality) ask their own feeds.
    /// </summary>
    [JsonIgnore]
    public virtual bool ReadsWeather => false;

    /// <summary>The forecast days it asks the weather feed for; null for the conditions now only.</summary>
    [JsonIgnore]
    public virtual int? ForecastDays => null;

    /// <summary>[S-3780] The shared weather cadence (settings › Online updates), never faster than open-meteo's own cycle.</summary>
    [JsonIgnore]
    public TimeSpan TickInterval => Sync.UpdateCadence.Interval(Sync.HostCadences.Weather);

    protected void CopyTo(WeatherConfig other)
    {
        other.Latitude = Latitude;
        other.Longitude = Longitude;
        other.LocationName = LocationName;
        other.UseDeviceLocation = UseDeviceLocation;
    }
}
