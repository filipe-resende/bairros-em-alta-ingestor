using BairrosEmAlta.Ingestor.Config;
using BairrosEmAlta.Ingestor.Domain;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace BairrosEmAlta.Ingestor.Repository;

public sealed class MongoIngestionJobRepository : IIngestionJobRepository
{
    private readonly IMongoCollection<IngestionJob> _collection;
    private readonly ILogger<MongoIngestionJobRepository> _logger;

    public MongoIngestionJobRepository(IMongoClient client, MongoSettings settings,
        ILogger<MongoIngestionJobRepository> logger)
    {
        _collection = client
            .GetDatabase(settings.Database)
            .GetCollection<IngestionJob>(settings.JobsCollection);
        _logger = logger;

        EnsureIndexes();
    }

    private void EnsureIndexes()
    {
        var indexes = new[]
        {
            new CreateIndexModel<IngestionJob>(
                Builders<IngestionJob>.IndexKeys.Ascending(j => j.CorrelationId),
                new CreateIndexOptions { Unique = true }),
            new CreateIndexModel<IngestionJob>(
                Builders<IngestionJob>.IndexKeys.Ascending(j => j.Status)),
            new CreateIndexModel<IngestionJob>(
                Builders<IngestionJob>.IndexKeys.Ascending(j => j.Bairro)),
        };
        _collection.Indexes.CreateMany(indexes);
    }

    public async Task CreateAsync(IngestionJob job, CancellationToken ct = default)
    {
        await _collection.InsertOneAsync(job, cancellationToken: ct);
        _logger.LogDebug("Job created: correlationId={CorrelationId}", job.CorrelationId);
    }

    public async Task UpdateAsync(IngestionJob job, CancellationToken ct = default)
    {
        var filter = Builders<IngestionJob>.Filter.Eq(j => j.CorrelationId, job.CorrelationId);
        await _collection.ReplaceOneAsync(filter, job, cancellationToken: ct);
    }

    public async Task<IngestionJob?> FindAsync(string correlationId, CancellationToken ct = default)
    {
        var filter = Builders<IngestionJob>.Filter.Eq(j => j.CorrelationId, correlationId);
        return await _collection.Find(filter).FirstOrDefaultAsync(ct);
    }
}
