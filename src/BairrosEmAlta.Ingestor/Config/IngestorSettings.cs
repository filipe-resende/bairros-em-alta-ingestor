namespace BairrosEmAlta.Ingestor.Config;

public class KafkaSettings
{
    public string Brokers { get; init; } = "localhost:9092";
    public string Topic { get; init; } = "bairros.ingest";
    public string GroupId { get; init; } = "bairros-ingestor-group";
    public string DlqTopic { get; init; } = "bairros.ingest.dlq";
    public int MaxRetries { get; init; } = 3;
}

public class FirecrawlSettings
{
    public string ApiKey { get; init; } = string.Empty;
    public string BaseUrl { get; init; } = "https://api.firecrawl.dev";
    public int PagesPerBairro { get; init; } = 5;
    public int Concurrency { get; init; } = 3;
    public int RetryCount { get; init; } = 3;
    public int RetryDelaySeconds { get; init; } = 2;
}

public class MongoSettings
{
    public string Uri { get; init; } = "mongodb://localhost:27017";
    public string Database { get; init; } = "bairros_em_alta";
    public string NeighborhoodsCollection { get; init; } = "neighborhoods";
    public string JobsCollection { get; init; } = "ingestion_jobs";
}
