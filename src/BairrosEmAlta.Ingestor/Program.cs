using BairrosEmAlta.Ingestor.Aggregator;
using BairrosEmAlta.Ingestor.Config;
using BairrosEmAlta.Ingestor.Kafka;
using BairrosEmAlta.Ingestor.Orchestrator;
using BairrosEmAlta.Ingestor.Repository;
using BairrosEmAlta.Ingestor.Scraper;
using MongoDB.Driver;

var builder = Host.CreateApplicationBuilder(args);

// ── Settings ──────────────────────────────────────────────────────────────────

var kafkaSettings    = builder.Configuration.GetSection("Kafka").Get<KafkaSettings>()    ?? new();
var firecrawlSettings = builder.Configuration.GetSection("Firecrawl").Get<FirecrawlSettings>() ?? new();
var mongoSettings    = builder.Configuration.GetSection("Mongo").Get<MongoSettings>()    ?? new();

builder.Services.AddSingleton(kafkaSettings);
builder.Services.AddSingleton(firecrawlSettings);
builder.Services.AddSingleton(mongoSettings);

// ── MongoDB ───────────────────────────────────────────────────────────────────

builder.Services.AddSingleton<IMongoClient>(_ =>
    new MongoClient(mongoSettings.Uri));

builder.Services.AddSingleton<INeighborhoodRepository, MongoNeighborhoodRepository>();
builder.Services.AddSingleton<IIngestionJobRepository, MongoIngestionJobRepository>();

// ── Firecrawl HTTP client ─────────────────────────────────────────────────────

builder.Services.AddHttpClient<IFirecrawlScraper, FirecrawlScraper>(client =>
{
    client.BaseAddress = new Uri(firecrawlSettings.BaseUrl);
    client.DefaultRequestHeaders.Add(
        "Authorization", $"Bearer {firecrawlSettings.ApiKey}");
    client.Timeout = TimeSpan.FromMinutes(2);
});

// ── Application services ──────────────────────────────────────────────────────

builder.Services.AddSingleton<MetricsAggregator>();
builder.Services.AddSingleton<IngestionOrchestrator>();
builder.Services.AddSingleton<DlqProducer>();

// ── Background worker ─────────────────────────────────────────────────────────

builder.Services.AddHostedService<KafkaConsumerWorker>();

var host = builder.Build();
host.Run();
