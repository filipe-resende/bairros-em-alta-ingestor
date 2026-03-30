using System.Text.Json.Serialization;

namespace BairrosEmAlta.Ingestor.Scraper;

// ── Request ──────────────────────────────────────────────────────────────────

public class FirecrawlScrapeRequest
{
    [JsonPropertyName("url")]
    public string Url { get; init; } = string.Empty;

    [JsonPropertyName("formats")]
    public string[] Formats { get; init; } = ["extract"];

    [JsonPropertyName("extract")]
    public FirecrawlExtractOptions Extract { get; init; } = new();
}

public class FirecrawlExtractOptions
{
    [JsonPropertyName("prompt")]
    public string Prompt { get; init; } = string.Empty;

    [JsonPropertyName("schema")]
    public object Schema { get; init; } = new();
}

// ── Response ─────────────────────────────────────────────────────────────────

public class FirecrawlScrapeResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; init; }

    [JsonPropertyName("data")]
    public FirecrawlDataPayload? Data { get; init; }
}

public class FirecrawlDataPayload
{
    [JsonPropertyName("extract")]
    public FirecrawlExtractPayload? Extract { get; init; }
}

public class FirecrawlExtractPayload
{
    [JsonPropertyName("listings")]
    public List<FirecrawlListing> Listings { get; init; } = [];
}

// ── Scraped listing (mirrors the JSON schema sent to Firecrawl) ───────────────

public class FirecrawlListing
{
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("price")]
    public string? Price { get; init; }

    [JsonPropertyName("price_numeric")]
    public double? PriceNumeric { get; init; }

    [JsonPropertyName("address")]
    public string? Address { get; init; }

    [JsonPropertyName("neighborhood")]
    public string? Neighborhood { get; init; }

    [JsonPropertyName("city")]
    public string? City { get; init; }

    [JsonPropertyName("state")]
    public string? State { get; init; }

    [JsonPropertyName("area_m2")]
    public int? AreaM2 { get; init; }

    [JsonPropertyName("bedrooms")]
    public int? Bedrooms { get; init; }

    [JsonPropertyName("bathrooms")]
    public int? Bathrooms { get; init; }

    [JsonPropertyName("parking_spots")]
    public int? ParkingSpots { get; init; }

    [JsonPropertyName("condominium_fee")]
    public double? CondominiumFee { get; init; }

    [JsonPropertyName("iptu")]
    public double? Iptu { get; init; }

    [JsonPropertyName("listing_type")]
    public string? ListingType { get; init; }

    [JsonPropertyName("property_type")]
    public string? PropertyType { get; init; }

    [JsonPropertyName("url")]
    public string? Url { get; init; }

    [JsonPropertyName("image_url")]
    public string? ImageUrl { get; init; }
}
