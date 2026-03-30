using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BairrosEmAlta.Ingestor.Domain;

/// <summary>
/// MongoDB document shape compatible with BairrosEmAlta.Domain.Entities.Neighborhood.
/// Field names match the .NET API's NeighborhoodDto for seamless cross-project reads.
/// </summary>
public class NeighborhoodDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public string Id { get; init; } = Guid.NewGuid().ToString();

    public string Name { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;  // "HighValorization" | "Growing" | "Stable"
    public double Latitude { get; init; }
    public double Longitude { get; init; }
    public int Score { get; init; }
    public string AnalystNote { get; init; } = string.Empty;
    public NeighborhoodMetricsDoc Metrics { get; init; } = new();
    public IReadOnlyList<NeighborhoodTransactionDoc> Transactions { get; init; } = [];

    // Ingestor metadata — ignored by the .NET API
    public int RawListingCount { get; init; }
    public string? LastIngestedAt { get; init; }
}

public class NeighborhoodMetricsDoc
{
    public double AppreciationRate { get; init; }
    public double AverageM2Price { get; init; }
    public int NewProjects { get; init; }
    public double DemandIndex { get; init; }
}

public class NeighborhoodTransactionDoc
{
    public string Address { get; init; } = string.Empty;
    public double Value { get; init; }
    public int Area { get; init; }
    public string Date { get; init; } = string.Empty;  // ISO "YYYY-MM-DD"
}
