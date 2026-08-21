# ThemedWeatherImages

[![CI](https://github.com/DA-Sandman-Jr/ThemedWeatherImages/actions/workflows/ci.yml/badge.svg)](https://github.com/DA-Sandman-Jr/ThemedWeatherImages/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/ThemedWeatherImages.svg)](https://www.nuget.org/packages/ThemedWeatherImages)

ThemedWeatherImages is a pair of .NET 8 libraries for building weather-aware themed imagery. One package adds a small ASP.NET Core read API; the other provides Azure Functions classes that generate images in the background through [AI Horde](https://stablehorde.net/).

The libraries own the reusable plumbing. A consuming application supplies its theme, subject, prompts, credentials, and storage configuration. The public [Before Forever After](https://beforeforeverafter.com) site is one example: it uses a squirrel theme, while another host can use any subject it chooses.

```mermaid
flowchart LR
    Visitor["Visitor"] --> API["ASP.NET Core weather and image API"]
    API --> Weather["Weather provider"]
    API --> Storage["Image storage"]
    Scheduler["Scheduled Azure Function"] --> Generator["AI Horde generation"]
    Generator --> Webhook["Webhook ingestion"]
    Webhook --> Storage
```

## Packages

| Package | Purpose |
|---|---|
| [`ThemedWeatherImages`](https://www.nuget.org/packages/ThemedWeatherImages) | Weather lookup, condition categorization, and a blob-backed image proxy for ASP.NET Core. |
| [`ThemedWeatherImages.Functions`](https://www.nuget.org/packages/ThemedWeatherImages.Functions) | Scheduled and manual image generation, webhook ingestion, and a generation-budget kill switch for Azure Functions isolated worker hosts. |

```bash
dotnet add package ThemedWeatherImages
dotnet add package ThemedWeatherImages.Functions
```

## Web host quick start

```csharp
builder.Services.AddControllers();
builder.Services.AddThemedWeatherImages(options =>
{
    options.Theme.DisplayName = "Weather Fox";
    options.Theme.SubjectName = "fox";
    options.Theme.SubjectSlug = "fox";
    options.Theme.ImageFileNamePrefix = "fox";
    options.WeatherApi.ApiKey = builder.Configuration["WeatherApi:ApiKey"];
    options.WeatherApi.DefaultIp = builder.Configuration["WeatherApi:DefaultIp"];
    options.Images.BlobBaseUrl = builder.Configuration["WeatherImages:BlobBaseUrl"];
    options.Images.BlobSasToken = builder.Configuration["WeatherImages:BlobSasToken"];
});
```

Required values are validated during registration, and a missing value fails startup with a message that identifies the option. See the [read-side package documentation](ThemedWeatherImages/README.md) for the full configuration reference.

## Functions host quick start

The Functions package contains function classes rather than a complete host. Create an isolated-worker project that references the package, call `AddThemedWeatherImageGenerationSupport`, register the remaining generation services, and bind your theme. The [Functions package documentation](ThemedWeatherImages.Functions/README.md) lists the complete registrations and app settings.

Two small reference hosts are included for local exploration:

- [ThemedWeatherImages.Host](ThemedWeatherImages.Host/Program.cs) — minimal web host.
- [ThemedWeatherImages.FunctionsHost](ThemedWeatherImages.FunctionsHost/Program.cs) — minimal Functions host.

Keep credentials in user secrets or local configuration. The sample Functions settings file is safe to copy to `local.settings.json` and fill in locally.

## Development

```bash
dotnet build ThemedWeatherImages.sln
dotnet test ThemedWeatherImages.sln
```

Run `scripts/install-hooks.sh` once per clone to enable the pre-commit formatting check. A small set of live-service tests runs only when its documented environment variables are configured; otherwise those tests skip, including in CI.

## Releasing

The CI workflow builds, tests, and packs every push and pull request. A `v*` tag runs the release workflow and publishes both packages through NuGet Trusted Publishing with a short-lived OIDC credential; the repository does not store a long-lived NuGet API key.

## History

This library was extracted from a private production project at commit `3dd3868`. The commit identifier is retained as architectural provenance; the private project contains the earlier history and now consumes these packages.

## License

[MIT](LICENSE)
