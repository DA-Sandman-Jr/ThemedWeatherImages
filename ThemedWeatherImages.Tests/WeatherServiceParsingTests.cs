#nullable enable

using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using ThemedWeatherImages.Services;
using ThemedWeatherImages.Tests.Helpers;
using Xunit;

namespace ThemedWeatherImages.Tests;

public class WeatherServiceParsingTests
{
    private const string FullConditionsJson = "{\"location\":{\"name\":\"Berlin\",\"country\":\"Germany\"},\"current\":{\"temp_f\":91.8,\"temp_c\":33.2,\"feelslike_f\":96.4,\"feelslike_c\":35.8,\"wind_mph\":11.9,\"wind_kph\":19.1,\"humidity\":42,\"condition\":{\"text\":\"Sunny\",\"code\":1000}}}";

    // ASP.NET Core serializes controller results with the web defaults.
    private static readonly JsonSerializerOptions WebJsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task GetCurrentWeatherAsync_ParsesWeatherResponse()
    {
        string json = "{\"location\":{\"name\":\"Seattle\",\"country\":\"United States of America\"},\"current\":{\"temp_f\":60.5,\"temp_c\":15.8,\"condition\":{\"text\":\"Sunny\",\"code\":1000}}}";
        var handler = new FakeHttpMessageHandler(json);
        var client = new HttpClient(handler);
        var factory = new FakeHttpClientFactory(client);
        WeatherService service = WeatherServiceTestFactory.CreateService(factory);

        (WeatherResponse? result, bool usedProxy) = await service.GetCurrentWeatherAsync("key", "1.2.3.4", 47, -122);

        Assert.True(usedProxy);
        Assert.Equal("Seattle", result.LocationName);
        Assert.Equal("60.5°F", result.DisplayTemperature);
        Assert.Equal("Sunny", result.Condition);
        Assert.Equal("1000", result.ConditionCode);
        Assert.Equal("Clear/Sunny", result.ConditionCategory);
        Assert.Contains("q=47", handler.LastRequest!.RequestUri!.Query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_UsesIpWhenNoCoordinates()
    {
        string json = "{\"location\":{\"name\":\"Paris\",\"country\":\"France\"},\"current\":{\"temp_f\":55.0,\"temp_c\":12.8,\"condition\":{\"text\":\"Cloudy\",\"code\":1006}}}";
        var handler = new FakeHttpMessageHandler(json);
        var client = new HttpClient(handler);
        var factory = new FakeHttpClientFactory(client);
        WeatherService service = WeatherServiceTestFactory.CreateService(factory);

        await service.GetCurrentWeatherAsync("key", "2.3.4.5", null, null);

        Assert.Contains("q=2.3.4.5", handler.LastRequest!.RequestUri!.Query, StringComparison.Ordinal);
    }

    [Fact]
    public void Map_FormatsTemperaturesWithInvariantCulture()
    {
        string json = "{\"location\":{\"name\":\"Berlin\",\"country\":\"Germany\"},\"current\":{\"temp_f\":91.8,\"temp_c\":33.2,\"condition\":{\"text\":\"Sunny\",\"code\":1000}}}";
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            // A comma-decimal host culture must not leak into the response
            // contract; the production host once serialized "33,2" here.
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            WeatherResponse result = WeatherApiResponseMapper.Map(json);

            Assert.Equal("33.2", result.TemperatureCelsius);
            Assert.Equal("91.8", result.TemperatureFahrenheit);
            Assert.Equal("33.2°C", result.DisplayTemperature);
            Assert.Contains("33.2°C", result.ResponseSummary, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_UsesCelsiusOutsideUnitedStates()
    {
        string json = "{\"location\":{\"name\":\"Vancouver\",\"country\":\"Canada\"},\"current\":{\"temp_f\":52.0,\"temp_c\":11.1,\"condition\":{\"text\":\"Overcast\",\"code\":1009}}}";
        var handler = new FakeHttpMessageHandler(json);
        var client = new HttpClient(handler);
        var factory = new FakeHttpClientFactory(client);
        WeatherService service = WeatherServiceTestFactory.CreateService(factory);

        (WeatherResponse? weather, bool usedProxy) = await service.GetCurrentWeatherAsync("key", "3.3.3.3", null, null);

        Assert.True(usedProxy);
        Assert.Equal("Vancouver", weather.LocationName);
        Assert.Equal("Canada", weather.LocationCountry);
        Assert.Equal("11.1°C", weather.DisplayTemperature);
        Assert.Equal("52", weather.TemperatureFahrenheit);
        Assert.Equal("11.1", weather.TemperatureCelsius);
        Assert.Equal("Overcast", weather.Condition);
        Assert.Equal("1009", weather.ConditionCode);
        Assert.Equal("Cloudy", weather.ConditionCategory);
        Assert.Contains("q=3.3.3.3", handler.LastRequest!.RequestUri!.Query, StringComparison.Ordinal);
    }

    [Fact]
    public void Map_IncludesFeelsLikeWindAndHumidityInBothUnits()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            // The new measurements share the temperatures' invariant-culture
            // contract: a comma-decimal host must still emit "11.9".
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            WeatherResponse result = WeatherApiResponseMapper.Map(FullConditionsJson);

            Assert.Equal("96.4", result.FeelsLikeFahrenheit);
            Assert.Equal("35.8", result.FeelsLikeCelsius);
            Assert.Equal("11.9", result.WindSpeedMph);
            Assert.Equal("19.1", result.WindSpeedKph);
            Assert.Equal("42", result.HumidityPercent);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void Map_LeavesFeelsLikeWindAndHumidityNullWhenProviderOmitsThem()
    {
        // Feels-like arrives as explicit nulls; wind and humidity are absent.
        string json = "{\"location\":{\"name\":\"Seattle\",\"country\":\"United States of America\"},\"current\":{\"temp_f\":60.5,\"temp_c\":15.8,\"feelslike_f\":null,\"feelslike_c\":null,\"condition\":{\"text\":\"Sunny\",\"code\":1000}}}";

        WeatherResponse result = WeatherApiResponseMapper.Map(json);

        Assert.Null(result.FeelsLikeFahrenheit);
        Assert.Null(result.FeelsLikeCelsius);
        Assert.Null(result.WindSpeedMph);
        Assert.Null(result.WindSpeedKph);
        Assert.Null(result.HumidityPercent);
        Assert.Equal("60.5°F", result.DisplayTemperature);
        Assert.Equal("Clear/Sunny", result.ConditionCategory);
    }

    [Fact]
    public void Serialize_UsesUnitExplicitPropertyNames()
    {
        // Consumers bind to these camelCase names.
        WeatherResponse result = WeatherApiResponseMapper.Map(FullConditionsJson);

        string serialized = JsonSerializer.Serialize(result, WebJsonOptions);
        using var document = JsonDocument.Parse(serialized);
        JsonElement root = document.RootElement;

        Assert.Equal("96.4", root.GetProperty("feelsLikeFahrenheit").GetString());
        Assert.Equal("35.8", root.GetProperty("feelsLikeCelsius").GetString());
        Assert.Equal("11.9", root.GetProperty("windSpeedMph").GetString());
        Assert.Equal("19.1", root.GetProperty("windSpeedKph").GetString());
        Assert.Equal("42", root.GetProperty("humidityPercent").GetString());
    }
}
