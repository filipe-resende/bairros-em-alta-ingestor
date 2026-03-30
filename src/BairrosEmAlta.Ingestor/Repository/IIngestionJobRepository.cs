using BairrosEmAlta.Ingestor.Domain;

namespace BairrosEmAlta.Ingestor.Repository;

public interface IIngestionJobRepository
{
    Task CreateAsync(IngestionJob job, CancellationToken ct = default);
    Task UpdateAsync(IngestionJob job, CancellationToken ct = default);
    Task<IngestionJob?> FindAsync(string correlationId, CancellationToken ct = default);
}
