using BairrosEmAlta.Ingestor.Aggregator;
using BairrosEmAlta.Ingestor.Config;
using BairrosEmAlta.Ingestor.Domain;
using BairrosEmAlta.Ingestor.Kafka;
using BairrosEmAlta.Ingestor.Repository;
using BairrosEmAlta.Ingestor.Scraper;
using Microsoft.Extensions.Logging;

namespace BairrosEmAlta.Ingestor.Orchestrator;

public sealed class IngestionOrchestrator
{
    private readonly IFirecrawlScraper _scraper;
    private readonly MetricsAggregator _aggregator;
    private readonly INeighborhoodRepository _neighborhoodRepo;
    private readonly IIngestionJobRepository _jobRepo;
    private readonly FirecrawlSettings _firecrawlSettings;
    private readonly ILogger<IngestionOrchestrator> _logger;

    public IngestionOrchestrator(
        IFirecrawlScraper scraper,
        MetricsAggregator aggregator,
        INeighborhoodRepository neighborhoodRepo,
        IIngestionJobRepository jobRepo,
        FirecrawlSettings firecrawlSettings,
        ILogger<IngestionOrchestrator> logger)
    {
        _scraper = scraper;
        _aggregator = aggregator;
        _neighborhoodRepo = neighborhoodRepo;
        _jobRepo = jobRepo;
        _firecrawlSettings = firecrawlSettings;
        _logger = logger;
    }

    public async Task RunAsync(KafkaIngestionMessage message, CancellationToken ct)
    {
        var job = new IngestionJob
        {
            CorrelationId  = message.CorrelationId,
            Bairro         = message.Bairro,
            Status         = JobStatus.Pending,
            PagesRequested = _firecrawlSettings.PagesPerBairro,
        };

        await _jobRepo.CreateAsync(job, ct);

        job.Status    = JobStatus.Running;
        job.StartedAt = DateTime.UtcNow.ToString("O");
        await _jobRepo.UpdateAsync(job, ct);

        _logger.LogInformation(
            "Ingestion started: correlationId={CorrelationId} bairro='{Bairro}'",
            message.CorrelationId, message.Bairro);

        IReadOnlyList<OlxPageResult> pageResults;
        try
        {
            pageResults = await _scraper.ScrapeAllPagesAsync(message.Bairro, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Scraping failed for bairro='{Bairro}'", message.Bairro);
            job.Status       = JobStatus.Failed;
            job.CompletedAt  = DateTime.UtcNow.ToString("O");
            job.ErrorMessage = ex.Message;
            await _jobRepo.UpdateAsync(job, ct);
            throw;
        }

        var succeeded = pageResults.Where(pr => pr.Success).ToList();
        var failed    = pageResults.Where(pr => !pr.Success).ToList();

        job.PageResults = pageResults.Select(pr => new PageIngestionResult
        {
            PageNumber   = pr.PageNumber,
            ListingCount = pr.Listings.Count,
            Success      = pr.Success,
            Error        = pr.Error,
        }).ToList();

        if (succeeded.Count == 0)
        {
            job.Status       = JobStatus.Failed;
            job.PagesFailed  = failed.Count;
            job.CompletedAt  = DateTime.UtcNow.ToString("O");
            job.ErrorMessage = "All pages failed to scrape";
            await _jobRepo.UpdateAsync(job, ct);
            throw new InvalidOperationException(
                $"All pages failed for bairro='{message.Bairro}'");
        }

        var existing = await _neighborhoodRepo.FindByNameAsync(message.Bairro, ct);
        var doc = _aggregator.Aggregate(message.Bairro, succeeded, existing);

        await _neighborhoodRepo.UpsertAsync(doc, ct);

        var totalListings = succeeded.Sum(pr => pr.Listings.Count);

        job.Status               = failed.Count == 0 ? JobStatus.Completed : JobStatus.Partial;
        job.PagesSucceeded       = succeeded.Count;
        job.PagesFailed          = failed.Count;
        job.TotalListingsScraped = totalListings;
        job.CompletedAt          = DateTime.UtcNow.ToString("O");
        await _jobRepo.UpdateAsync(job, ct);

        _logger.LogInformation(
            "Ingestion {Status}: correlationId={CorrelationId} bairro='{Bairro}' " +
            "listings={Listings} ok={Ok} failed={Failed}",
            job.Status, message.CorrelationId, message.Bairro,
            totalListings, succeeded.Count, failed.Count);
    }
}
