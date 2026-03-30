using BairrosEmAlta.Ingestor.Domain;

namespace BairrosEmAlta.Ingestor.Repository;

public interface INeighborhoodRepository
{
    Task UpsertAsync(NeighborhoodDocument doc, CancellationToken ct = default);
    Task<NeighborhoodDocument?> FindByNameAsync(string name, CancellationToken ct = default);
}
