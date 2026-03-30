namespace BairrosEmAlta.Ingestor.Domain;

public class IngestionJob
{
    public string CorrelationId { get; init; } = string.Empty;
    public string Bairro { get; init; } = string.Empty;
    public JobStatus Status { get; set; } = JobStatus.Pending;
    public string CreatedAt { get; init; } = DateTime.UtcNow.ToString("O");
    public string? StartedAt { get; set; }
    public string? CompletedAt { get; set; }
    public int PagesRequested { get; init; }
    public int PagesSucceeded { get; set; }
    public int PagesFailed { get; set; }
    public int TotalListingsScraped { get; set; }
    public IList<PageIngestionResult> PageResults { get; set; } = [];
    public string? ErrorMessage { get; set; }
}

public class PageIngestionResult
{
    public int PageNumber { get; init; }
    public int ListingCount { get; init; }
    public bool Success { get; init; }
    public string? Error { get; init; }
}
