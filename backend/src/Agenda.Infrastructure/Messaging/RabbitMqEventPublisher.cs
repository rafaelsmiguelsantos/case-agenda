using System.Text;
using System.Text.Json;
using Agenda.Application.Ports;
using Agenda.Domain.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Agenda.Infrastructure.Messaging;

/// <summary>
/// RabbitMQ adapter for <see cref="IEventPublisher"/>. Domain events are
/// published to a durable topic exchange using the event name as the routing
/// key, e.g. <c>agenda.contact.created</c>, so consumers can subscribe to a
/// single event or to <c>agenda.contact.*</c>.
/// <para>
/// The connection is opened on first use and reused. A broker that is
/// unreachable degrades the feature, never the request: the caller logs and
/// carries on (see <c>UnitOfWork</c>).
/// </para>
/// </summary>
internal sealed class RabbitMqEventPublisher : IEventPublisher, IAsyncDisposable
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);

    private IConnection? _connection;

    public RabbitMqEventPublisher(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqEventPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public Task PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        PublishAsync([domainEvent], cancellationToken);

    public async Task PublishAsync(
        IEnumerable<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default)
    {
        var events = domainEvents.ToArray();

        if (events.Length == 0)
        {
            return;
        }

        var connection = await GetConnectionAsync(cancellationToken);

        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: _options.Exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        foreach (var domainEvent in events)
        {
            var body = JsonSerializer.SerializeToUtf8Bytes(
                new EventEnvelope(
                    domainEvent.EventId,
                    domainEvent.EventName,
                    domainEvent.OccurredAtUtc,
                    domainEvent),
                SerializerOptions);

            var properties = new BasicProperties
            {
                ContentType = "application/json",
                ContentEncoding = Encoding.UTF8.WebName,
                MessageId = domainEvent.EventId.ToString(),
                Type = domainEvent.EventName,
                Timestamp = new AmqpTimestamp(domainEvent.OccurredAtUtc.ToUnixTimeSeconds()),
                DeliveryMode = DeliveryModes.Persistent,
            };

            await channel.BasicPublishAsync(
                exchange: _options.Exchange,
                routingKey: domainEvent.EventName,
                mandatory: false,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Published {EventName} ({EventId}) to exchange {Exchange}",
                domainEvent.EventName,
                domainEvent.EventId,
                _options.Exchange);
        }
    }

    private async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken)
    {
        if (_connection is { IsOpen: true })
        {
            return _connection;
        }

        await _connectionLock.WaitAsync(cancellationToken);

        try
        {
            if (_connection is { IsOpen: true })
            {
                return _connection;
            }

            var factory = new ConnectionFactory
            {
                HostName = _options.HostName,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password,
                VirtualHost = _options.VirtualHost,
                ClientProvidedName = "agenda-api",
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);

            _logger.LogInformation(
                "Connected to RabbitMQ at {Host}:{Port}",
                _options.HostName,
                _options.Port);

            return _connection;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }

        _connectionLock.Dispose();
    }

    /// <summary>Wire format: metadata plus the event payload.</summary>
    private sealed record EventEnvelope(
        Guid EventId,
        string EventName,
        DateTimeOffset OccurredAtUtc,
        IDomainEvent Payload);
}
