using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using PdfProcessor.Common.Messages;

namespace PdfProcessor.Api.Messaging;

public sealed class RabbitMqPublisher : IDisposable
{
    private readonly ConnectionFactory _factory;
    private readonly ILogger<RabbitMqPublisher> _logger;
    private IConnection? _connection;
    private IModel? _channel;
    private const string QueueName = "pdf-processing";

    public RabbitMqPublisher(IConfiguration config, ILogger<RabbitMqPublisher> logger)
    {
        _logger = logger;
        _factory = new ConnectionFactory
        {
            HostName = config["RabbitMQ:Host"] ?? throw new InvalidOperationException("RabbitMQ:Host is required."),
            UserName = config["RabbitMQ:Username"] ?? throw new InvalidOperationException("RabbitMQ:Username is required."),
            Password = config["RabbitMQ:Password"] ?? throw new InvalidOperationException("RabbitMQ:Password is required.")
        };
    }

    private void EnsureConnected()
    {
        if (_connection?.IsOpen == true && _channel?.IsOpen == true)
            return;

        _logger.LogInformation("Connecting to RabbitMQ at {Host}...", _factory.HostName);
        _connection?.Dispose();
        _connection = _factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.QueueDeclare(QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);
        _logger.LogInformation("Connected to RabbitMQ.");
    }

    public void Publish(PdfUploadedMessage message)
    {
        EnsureConnected();

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
        var props = _channel!.CreateBasicProperties();
        props.Persistent = true;

        _channel.BasicPublish(exchange: string.Empty, routingKey: QueueName, basicProperties: props, body: body);
        _logger.LogInformation("Published message for document {DocumentId}", message.DocumentId);
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}
