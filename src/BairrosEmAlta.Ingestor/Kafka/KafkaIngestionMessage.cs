using System.Text.Json.Serialization;

namespace BairrosEmAlta.Ingestor.Kafka;

public record KafkaIngestionMessage(
    [property: JsonPropertyName("correlationId")] string CorrelationId,
    [property: JsonPropertyName("bairro")] string Bairro
);
