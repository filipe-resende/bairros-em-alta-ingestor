using System.Text.Json;
using Confluent.Kafka;
using BairrosEmAlta.Ingestor.Config;
using BairrosEmAlta.Ingestor.Orchestrator;

namespace BairrosEmAlta.Ingestor.Kafka;

public sealed class KafkaConsumerWorker : BackgroundService
{
    private readonly KafkaSettings _settings;
    private readonly IngestionOrchestrator _orchestrator;
    private readonly DlqProducer _dlq;
    private readonly ILogger<KafkaConsumerWorker> _logger;

    public KafkaConsumerWorker(
        KafkaSettings settings,
        IngestionOrchestrator orchestrator,
        DlqProducer dlq,
        ILogger<KafkaConsumerWorker> logger)
    {
        _settings = settings;
        _orchestrator = orchestrator;
        _dlq = dlq;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        _logger.LogInformation(
            "Kafka consumer starting on topic '{Topic}'", _settings.Topic);

        using var consumer = BuildConsumer();
        consumer.Subscribe(_settings.Topic);

        while (!ct.IsCancellationRequested)
        {
            ConsumeResult<string, string>? result = null;
            try
            {
                result = consumer.Consume(ct);
                if (result is null) continue;

                var message = JsonSerializer.Deserialize<KafkaIngestionMessage>(
                    result.Message.Value,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (message is null)
                {
                    _logger.LogWarning("Could not deserialize message: {Value}", result.Message.Value);
                    consumer.Commit(result);
                    continue;
                }

                await HandleWithRetryAsync(message, consumer, result, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Kafka consume error");
                await Task.Delay(TimeSpan.FromSeconds(1), ct);
            }
        }

        consumer.Close();
        _logger.LogInformation("Kafka consumer stopped");
    }

    private async Task HandleWithRetryAsync(
        KafkaIngestionMessage message,
        IConsumer<string, string> consumer,
        ConsumeResult<string, string> result,
        CancellationToken ct)
    {
        Exception? lastError = null;

        for (int attempt = 1; attempt <= _settings.MaxRetries; attempt++)
        {
            try
            {
                _logger.LogInformation(
                    "Processing correlationId={CorrelationId} bairro='{Bairro}'",
                    message.CorrelationId, message.Bairro);

                await _orchestrator.RunAsync(message, ct);
                consumer.Commit(result);
                return;
            }
            catch (Exception ex)
            {
                lastError = ex;
                _logger.LogWarning(
                    "Attempt {Attempt}/{Max} failed for correlationId={CorrelationId}: {Error}",
                    attempt, _settings.MaxRetries, message.CorrelationId, ex.Message);

                if (attempt < _settings.MaxRetries)
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), ct);
            }
        }

        _logger.LogError(
            "All retries exhausted for correlationId={CorrelationId}, sending to DLQ",
            message.CorrelationId);

        await _dlq.SendAsync(message, lastError?.Message ?? "Unknown error");
        consumer.Commit(result);
    }

    private IConsumer<string, string> BuildConsumer() =>
        new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = _settings.Brokers,
            GroupId = _settings.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
        }).Build();
}
