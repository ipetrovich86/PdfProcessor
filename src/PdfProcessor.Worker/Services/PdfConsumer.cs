using System.Diagnostics;
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;
using PdfProcessor.Common.Messages;
using PdfProcessor.Worker.Data;

namespace PdfProcessor.Worker.Services;

public sealed class PdfConsumer(
    IConfiguration config,
    ILogger<PdfConsumer> logger,
    IDocumentRepository repository,
    PdfTextExtractor extractor) : BackgroundService
{
    private const string QueueName = "pdf-processing";

    private readonly ConnectionFactory _factory = new()
    {
        HostName = config["RabbitMQ:Host"] ?? throw new InvalidOperationException("RabbitMQ:Host is required."),
        UserName = config["RabbitMQ:Username"] ?? throw new InvalidOperationException("RabbitMQ:Username is required."),
        Password = config["RabbitMQ:Password"] ?? throw new InvalidOperationException("RabbitMQ:Password is required."),
        DispatchConsumersAsync = true
    };

    private IConnection? _connection;
    private IModel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _channel = await ConnectWithRetryAsync(stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += HandleMessageAsync;
        _channel.BasicConsume(QueueName, autoAck: false, consumer: consumer);

        logger.LogInformation("Worker is listening on queue '{Queue}'.", QueueName);
        await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private async Task HandleMessageAsync(object _, BasicDeliverEventArgs ea)
    {
        PdfUploadedMessage? message = null;
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            message = JsonSerializer.Deserialize<PdfUploadedMessage>(json)
                ?? throw new InvalidOperationException("Deserialized message is null.");

            logger.LogInformation("Processing document {DocumentId}.", message.DocumentId);
            await repository.UpdateStatusAsync(message.DocumentId, "processing");

            var text = extractor.Extract(message.FilePath);
            await repository.UpdateCompletedAsync(message.DocumentId, text);

            logger.LogInformation("Document {DocumentId} completed ({Chars} chars).", message.DocumentId, text.Length);
            _channel!.BasicAck(ea.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process document {DocumentId}.", message?.DocumentId);
            if (message is not null)
                await repository.UpdateFailedAsync(message.DocumentId, ex.Message);
            _channel!.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
        }
    }

    private async Task<IModel> ConnectWithRetryAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                _connection = _factory.CreateConnection();
                var channel = _connection.CreateModel();
                channel.QueueDeclare(QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);
                channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);
                logger.LogInformation("Connected to RabbitMQ at {Host}.", _factory.HostName);
                return channel;
            }
            catch (BrokerUnreachableException ex)
            {
                logger.LogWarning(ex, "RabbitMQ not reachable, retrying in 5 s...");
                await Task.Delay(TimeSpan.FromSeconds(5), ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }

        ct.ThrowIfCancellationRequested();
        throw new UnreachableException();
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
