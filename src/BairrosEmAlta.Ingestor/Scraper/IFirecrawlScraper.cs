using BairrosEmAlta.Ingestor.Domain;

namespace BairrosEmAlta.Ingestor.Scraper;

public interface IFirecrawlScraper
{
    Task<IReadOnlyList<OlxPageResult>> ScrapeAllPagesAsync(
        string bairro, CancellationToken ct = default);
}
