using BairrosEmAlta.Ingestor.Domain;

namespace BairrosEmAlta.Ingestor.Aggregator;

public class MetricsAggregator
{
    // Static BH neighborhood coordinates — extend as needed
    private static readonly Dictionary<string, (double Lat, double Lng)> BairroCoords = new(
        StringComparer.OrdinalIgnoreCase)
    {
        ["savassi"]          = (-19.9368, -43.9369),
        ["lourdes"]          = (-19.9312, -43.9404),
        ["buritis"]          = (-19.9746, -43.9718),
        ["cidade nova"]      = (-19.9180, -43.9280),
        ["pampulha"]         = (-19.8672, -43.9688),
        ["barreiro"]         = (-20.0128, -44.0278),
        ["funcionários"]     = (-19.9321, -43.9440),
        ["sion"]             = (-19.9544, -43.9421),
        ["santa efigênia"]   = (-19.9208, -43.9294),
        ["floresta"]         = (-19.9146, -43.9244),
        ["nova suíssa"]      = (-19.9290, -43.9710),
        ["gutierrez"]        = (-19.9546, -43.9633),
        ["serra"]            = (-19.9494, -43.9318),
        ["belvedere"]        = (-19.9698, -43.9378),
        ["mangabeiras"]      = (-19.9626, -43.9295),
    };

    private static readonly (double Lat, double Lng) DefaultCoords = (-19.9191, -43.9386); // BH center

    public NeighborhoodDocument Aggregate(
        string bairro,
        IReadOnlyList<OlxPageResult> pageResults,
        NeighborhoodDocument? existing = null)
    {
        var allListings = pageResults.SelectMany(pr => pr.Listings).ToList();
        var saleListings = allListings.Where(l => l.ListingType != "rent").ToList();
        var priced = saleListings.Where(l => l.PriceNumeric is > 0).ToList();
        var withArea = priced.Where(l => l.AreaM2 is > 0).ToList();

        var avgM2 = withArea.Count > 0
            ? Math.Round(withArea.Average(l => l.PriceNumeric!.Value / l.AreaM2!.Value), 2)
            : 0.0;

        var appreciationRate = ComputeAppreciationRate(withArea, avgM2);
        var demandIndex = Math.Round(Math.Min(10.0, priced.Count / 10.0), 2);
        var newProjects = saleListings.Count(l =>
            l.PropertyType is "apartment" or "commercial" && l.PriceNumeric is > 0);

        var status = DetermineStatus(avgM2, appreciationRate);
        var score = ComputeScore(appreciationRate, demandIndex, newProjects);
        var transactions = BuildTransactions(withArea.Take(20));
        var coords = BairroCoords.TryGetValue(bairro.Trim(), out var c) ? c : DefaultCoords;

        var analystNote = existing?.AnalystNote is { Length: > 0 } note
            ? note
            : $"Dados atualizados automaticamente com base em {allListings.Count} anúncios OLX.";

        return new NeighborhoodDocument
        {
            Id                = existing?.Id ?? Guid.NewGuid().ToString(),
            Name              = bairro,
            Status            = status,
            Latitude          = coords.Lat,
            Longitude         = coords.Lng,
            Score             = score,
            AnalystNote       = analystNote,
            Metrics           = new NeighborhoodMetricsDoc
            {
                AppreciationRate = appreciationRate,
                AverageM2Price   = avgM2,
                NewProjects      = newProjects,
                DemandIndex      = demandIndex,
            },
            Transactions      = transactions,
            RawListingCount   = allListings.Count,
            LastIngestedAt    = DateTime.UtcNow.ToString("O"),
        };
    }

    private static double ComputeAppreciationRate(List<OlxListing> withArea, double avgM2)
    {
        // Heuristic: appreciation relative to BH baseline (R$ 7,000/m²)
        if (withArea.Count == 0) return 0.0;
        const double bhBaseline = 7000.0;
        var rate = (avgM2 - bhBaseline) / bhBaseline * 100.0;
        return Math.Round(Math.Max(-10.0, Math.Min(30.0, rate)), 2);
    }

    private static string DetermineStatus(double avgM2, double appreciationRate) =>
        (appreciationRate >= 10.0 || avgM2 >= 11000) ? "HighValorization" :
        (appreciationRate >= 4.0  || avgM2 >= 6000)  ? "Growing" :
        "Stable";

    private static int ComputeScore(double rate, double demand, int newProjects) =>
        Math.Max(0, Math.Min(100, (int)Math.Round(rate * 4.0 + demand * 5.0 + newProjects * 0.5)));

    private static IReadOnlyList<NeighborhoodTransactionDoc> BuildTransactions(
        IEnumerable<OlxListing> listings)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
        return listings
            .Where(l => l.PriceNumeric is > 0 && l.AreaM2 is > 0)
            .Select(l => new NeighborhoodTransactionDoc
            {
                Address = l.Address ?? l.Title ?? "Endereço não informado",
                Value   = l.PriceNumeric!.Value,
                Area    = l.AreaM2!.Value,
                Date    = today,
            })
            .ToList();
    }
}
