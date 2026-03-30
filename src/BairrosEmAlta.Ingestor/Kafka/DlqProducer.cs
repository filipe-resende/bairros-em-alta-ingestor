using System.Text.Json;
using Confluent.Kafka;
using BairrosEmAlta.Ingestor.Config;
using Microsoft.Extensions.Logging;

namespace BairrosEmAlta.Ingestor.Kafka;

public sealed class DlqProducer : IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly KafkaSettings _settings;
    private readonly ILogger<DlqProducer> _logger;

    public DlqProducer(KafkaSettings settings, ILogger<DlqProducer> logger)
    {
        _settings = settings;
        _logger = logger;
        _producer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = settings.Brokers,
        }).Build();
    }

    public async Task SendAsync(KafkaIngestionMessage original, string error)
    {
        var dlqPayload = new
        {
            original.CorrelationId,
            original.Bairro,
            DlqError = error,
            DlqTimestamp = DateTime.UtcNow.ToString("O"),
        };

        try
        {
            await _producer.ProduceAsync(
                _settings.DlqTopic,
                new Message<string, string>
                {
                    Key = original.CorrelationId,
                    Value = JsonSerializer.Serialize(dlqPayload),
                });
            _logger.LogInformation(
                "Message sent to DLQ topic '{Topic}'", _settings.DlqTopic);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send message to DLQ");
        }
    }

    public void Dispose() => _producer.Dispose();
}
