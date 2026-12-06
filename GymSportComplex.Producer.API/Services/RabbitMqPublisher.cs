using System.Text;
using System.Text.Json;
using GymSportComplex.Common.Events;
using RabbitMQ.Client;

namespace GymSportComplex.Producer.API.Services;

public class RabbitMqPublisher : IDisposable
{
    private const string ExchangeName = "gym.events.exchange";
    private readonly IConnection _connection;
    private readonly IModel _channel;

    public RabbitMqPublisher(IConfiguration config)
    {
        // Вставте сюди свій рядок підключення з CloudAMQP
        var amqpUrl = config["RabbitMqUrl"] ?? "amqps://aockxmbv:idZSpySBVBflak5yWcWusOTTGTtfR25f@swallow.lmq.cloudamqp.com/aockxmbv";
        var factory = new ConnectionFactory { Uri = new Uri(amqpUrl) };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(exchange: ExchangeName, type: ExchangeType.Topic, durable: true);
    }

    public void Publish(IEvent @event)
    {
        string routingKey = @event switch
        {
            SubscriptionPurchased => "subscription.created",
            VisitDeducted => "subscription.visit_deducted",
            SubscriptionFrozen => "subscription.frozen",
            SubscriptionExpired => "subscription.expired",
            _ => "subscription.other"
        };

        var props = _channel.CreateBasicProperties();
        props.Headers = new Dictionary<string, object>
        {
            { "EventType", @event.GetType().Name }
        };

        var json = JsonSerializer.Serialize(@event, @event.GetType());
        var body = Encoding.UTF8.GetBytes(json);

        _channel.BasicPublish(
            exchange: ExchangeName,
            routingKey: routingKey,
            basicProperties: props,
            body: body
        );
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}