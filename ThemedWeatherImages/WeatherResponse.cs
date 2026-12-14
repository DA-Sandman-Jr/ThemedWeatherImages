namespace ThemedWeatherImages;

public class WeatherResponse
{
    public WeatherResponse()
    {
    }

    public WeatherResponse(string? locationName, string? displayTemperature, string? temperatureFahrenheit, string? temperatureCelsius, string? condition, string? conditionCode, string? conditionCategory, string? locationCountry, string? responseSummary)
    {
        LocationName = locationName;
        DisplayTemperature = displayTemperature;
        TemperatureFahrenheit = temperatureFahrenheit;
        TemperatureCelsius = temperatureCelsius;
        Condition = condition;
        ConditionCode = conditionCode;
        ConditionCategory = conditionCategory;
        LocationCountry = locationCountry;
        ResponseSummary = responseSummary;
    }

    public string? Condition { get; set; }
    public string? ConditionCategory { get; set; }
    public string? ConditionCode { get; set; }
    public string? DisplayTemperature { get; set; }

    /// <summary>Feels-like temperature in degrees Celsius, or <see langword="null"/> when the provider omits it.</summary>
    public string? FeelsLikeCelsius { get; set; }

    /// <summary>Feels-like temperature in degrees Fahrenheit, or <see langword="null"/> when the provider omits it.</summary>
    public string? FeelsLikeFahrenheit { get; set; }

    /// <summary>Relative humidity as a percentage from 0 to 100, or <see langword="null"/> when the provider omits it.</summary>
    public string? HumidityPercent { get; set; }

    public string? LocationCountry { get; set; }
    public string? LocationName { get; set; }
    public string? ResponseSummary { get; set; }
    public string? TemperatureCelsius { get; set; }
    public string? TemperatureFahrenheit { get; set; }

    /// <summary>Sustained wind speed in kilometres per hour, or <see langword="null"/> when the provider omits it.</summary>
    public string? WindSpeedKph { get; set; }

    /// <summary>Sustained wind speed in miles per hour, or <see langword="null"/> when the provider omits it.</summary>
    public string? WindSpeedMph { get; set; }
}
