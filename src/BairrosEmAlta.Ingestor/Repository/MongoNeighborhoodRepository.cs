using BairrosEmAlta.Ingestor.Config;
using BairrosEmAlta.Ingestor.Domain;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace BairrosEmAlta.Ingestor.Repository;

public sealed class MongoNeighborhoodRepository : INeighborhoodRepository
{
    private readonly IMongoCollection<NeighborhoodDocument> _collection;
    private readonly ILogger<MongoNeighborhoodRepository> _logger;

    public MongoNeighborhoodRepository(IMongoClient client, MongoSettings settings,
        ILogger<MongoNeighborhoodRepository> logger)
    {
        _collection = client
            .GetDatabase(settings.Database)
            .GetCollection<NeighborhoodDocument>(settings.NeighborhoodsCollection);
        _logger = logger;

        EnsureIndexes();
    }

    private void EnsureIndexes()
    {
        var index = Builders<NeighborhoodDocument>.IndexKeys.Ascending(d => d.Name);
        _collection.Indexes.CreateOne(
            new CreateIndexModel<NeighborhoodDocument>(
                index, new CreateIndexOptions { Unique = true }));
    }

    public async Task UpsertAsync(NeighborhoodDocument doc, CancellationToken ct = default)
    {
        var filter = Builders<NeighborhoodDocument>.Filter.Eq(d => d.Name, doc.Name);
        var options = new ReplaceOptions { IsUpsert = true };

        await _collection.ReplaceOneAsync(filter, doc, options, ct);

        _logger.LogInformation("Upserted neighborhood '{Name}'", doc.Name);
    }

    public async Task<NeighborhoodDocument?> FindByNameAsync(
        string name, CancellationToken ct = default)
    {
        var filter = Builders<NeighborhoodDocument>.Filter.Eq(d => d.Name, name);
        return await _collection.Find(filter).FirstOrDefaultAsync(ct);
    }
}
