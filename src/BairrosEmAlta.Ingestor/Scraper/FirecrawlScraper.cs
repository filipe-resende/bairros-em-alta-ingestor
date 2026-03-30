using System.Net.Http.Json;
using System.Text.Json;
using System.Web;
using BairrosEmAlta.Ingestor.Config;
using BairrosEmAlta.Ingestor.Domain;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

namespace BairrosEmAlta.Ingestor.Scraper;

public sealed class FirecrawlScraper : IFirecrawlScraper
{
    private const string ExtractPrompt =
        "Extract all real estate listings visible on this OLX search results page. " +
        "For each listing extract: title, full description, price as text and as a number " +
        "(remove 'R$' and separators like dots, keep only digits and decimal separator), " +
        "address/street, neighborhood (bairro), city, state (MG), area in m², number of bedrooms, " +
        "bathrooms, parking spots, condominium monthly fee, IPTU annual value, " +
        "whether it is for sale or rent (listing_type: sale|rent), " +
        "property type (house/apartment/commercial/land/other), the listing URL, " +
        "and the first image URL. " +
        "Return only real estate property listings located in Minas Gerais, Brazil.";

    private static readonly object ExtractSchema = new
    {
        type = "object",
        properties = new
        {
            listings = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        title           = new { type = "string" },
                        description     = new { type = "string" },
                        price           = new { type = "string" },
                        price_numeric   = new { type = "number" },
                        address         = new { type = "string" },
                        neighborhood    = new { type = "string" },
                        city            = new { type = "string" },
                        state           = new { type = "string" },
                        area_m2         = new { type = "integer" },
                        bedrooms        = new { type = "integer" },
                        bathrooms       = new { type = "integer" },
                        parking_spots   = new { type = "integer" },
                        condominium_fee = new { type = "number" },
                        iptu            = new { type = "number" },
                        listing_type    = new { type = "string", @enum = new[] { "sale", "rent" } },
                        property_type   = new
                        {
                            type = "string",
                            @enum = new[] { "house", "apartment", "commercial", "land", "other" },
                        },
                        url       = new { type = "string" },
                        image_url = new { type = "string" },
                    },
                },
            },
        },
        required = new[] { "listings" },
    };

    private readonly HttpClient _http;
    private readonly FirecrawlSettings _settings;
    private readonly ResiliencePipeline _retryPipeline;
    private readonly SemaphoreSlim _semaphore;
    private readonly ILogger<FirecrawlScraper> _logger;

    public FirecrawlScraper(
        HttpClient http,
        FirecrawlSettings settings,
        ILogger<FirecrawlScraper> logger)
    {
        _http = http;
        _settings = settings;
        _logger = logger;
        _semaphore = new SemaphoreSlim(settings.Concurrency);

        _retryPipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = settings.RetryCount,
                Delay = TimeSpan.FromSeconds(settings.RetryDelaySeconds),
                BackoffType = DelayBackoffType.Exponential,
                OnRetry = args =>
                {
                    _logger.LogWarning(
                        "Firecrawl retry {Attempt}/{Max}: {Exception}",
                        args.AttemptNumber + 1, settings.RetryCount,
                        args.Outcome.Exception?.Message);
                    return ValueTask.CompletedTask;
                },
            })
            .Build();
    }

    public async Task<IReadOnlyList<OlxPageResult>> ScrapeAllPagesAsync(
        string bairro, CancellationToken ct = default)
    {
        var tasks = Enumerable
            .Range(1, _settings.PagesPerBairro)
            .Select(page => ScrapePageSafeAsync(bairro, page, ct));

        return await Task.WhenAll(tasks);
    }

    private async Task<OlxPageResult> ScrapePageSafeAsync(
        string bairro, int pageNumber, CancellationToken ct)
    {
        await _semaphore.WaitAsync(ct);
        try
        {
            var listings = await _retryPipeline.ExecuteAsync(
                async token => await ScrapePageAsync(bairro, pageNumber, token), ct);

            _logger.LogInformation(
                "Page {Page} scraped: {Count} listings (bairro='{Bairro}')",
                pageNumber, listings.Count, bairro);

            return new OlxPageResult
            {
                PageNumber = pageNumber,
                Listings = listings,
                Success = true,
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Page {Page} failed for bairro='{Bairro}': {Error}",
                pageNumber, bairro, ex.Message);

            return new OlxPageResult
            {
                PageNumber = pageNumber,
                Listings = [],
                Success = false,
                Error = ex.Message,
            };
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task<IReadOnlyList<OlxListing>> ScrapePageAsync(
        string bairro, int pageNumber, CancellationToken ct)
    {
        var url = BuildOlxUrl(bairro, pageNumber);

        var request = new FirecrawlScrapeRequest
        {
            Url = url,
            Formats = ["extract"],
            Extract = new FirecrawlExtractOptions
            {
                Prompt = ExtractPrompt,
                Schema = ExtractSchema,
            },
        };

        var response = await _http.PostAsJsonAsync("/v1/scrape", request, ct);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<FirecrawlScrapeResponse>(
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, ct);

        var rawListings = body?.Data?.Extract?.Listings ?? [];

        return rawListings.Select(MapListing).ToList();
    }

    private static string BuildOlxUrl(string bairro, int page)
    {
        var encoded = HttpUtility.UrlEncode(bairro);
        return page == 1
            ? $"https://www.olx.com.br/estado-mg?q={encoded}"
            : $"https://www.olx.com.br/estado-mg?q={encoded}&o={page}";
    }

    private static OlxListing MapListing(FirecrawlListing src) => new()
    {
        Title          = src.Title,
        Description    = src.Description,
        Price          = src.Price,
        PriceNumeric   = src.PriceNumeric,
        Address        = src.Address,
        Neighborhood   = src.Neighborhood,
        City           = src.City,
        State          = src.State,
        AreaM2         = src.AreaM2,
        Bedrooms       = src.Bedrooms,
        Bathrooms      = src.Bathrooms,
        ParkingSpots   = src.ParkingSpots,
        CondominiumFee = src.CondominiumFee,
        Iptu           = src.Iptu,
        ListingType    = src.ListingType,
        PropertyType   = src.PropertyType,
        Url            = src.Url,
        ImageUrl       = src.ImageUrl,
    };
}
