namespace BairrosEmAlta.Ingestor.Domain;

public class OlxListing
{
    public string? Title { get; init; }
    public string? Description { get; init; }
    public string? Price { get; init; }
    public double? PriceNumeric { get; init; }
    public string? Address { get; init; }
    public string? Neighborhood { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public int? AreaM2 { get; init; }
    public int? Bedrooms { get; init; }
    public int? Bathrooms { get; init; }
    public int? ParkingSpots { get; init; }
    public double? CondominiumFee { get; init; }
    public double? Iptu { get; init; }
    public string? ListingType { get; init; }   // "sale" | "rent"
    public string? PropertyType { get; init; }  // "house" | "apartment" | "commercial" | "land" | "other"
    public string? Url { get; init; }
    public string? ImageUrl { get; init; }
}

public class OlxPageResult
{
    public int PageNumber { get; init; }
    public IReadOnlyList<OlxListing> Listings { get; init; } = [];
    public bool Success { get; init; } = true;
    public string? Error { get; init; }
}
