using System.Text;
using System.Text.Json;
using GymSportComplex.Common.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = WebApplication.CreateBuilder(args);

// Реєструємо фоновий слухач подій сповіщень
builder.Services.AddHostedService<RabbitMqNotificationWorker>();

var app = builder.Build();

// Синхронний REST-ендпоінт для класичного підходу
app.MapPost("/api/notifications/send", async (NotificationRequest req) =>
{
    await Task.Delay(50); // Імітація роботи шлюзу відправки Push
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"[PUSH REST] Сповіщення надіслано ({req.Type}): {req.Message}");
    Console.ResetColor();
    return Results.Ok(new { Sent = true });
});

app.Run(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://localhost:5108");

// --- Фоновий воркер для Event-Driven хореографії ---
public class RabbitMqNotificationWorker : BackgroundService
{
    private readonly IConfiguration _config;
    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMqNotificationWorker(IConfiguration config) => _config = config;

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Вставте сюди ваш URL із CloudAMQP
        var amqpUrl = _config["RabbitMqUrl"] ?? "amqps://aockxmbv:idZSpySBVBflak5yWcWusOTTGTtfR25f@swallow.lmq.cloudamqp.com/aockxmbv";
        var factory = new ConnectionFactory { Uri = new Uri(amqpUrl) };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare("gym.events.exchange", ExchangeType.Topic, durable: true);
        _channel.QueueDeclare("gym.microservice.notifications", durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind("gym.microservice.notifications", "gym.events.exchange", "subscription.*");

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
        {
            await Task.Delay(40);
            var payload = Encoding.UTF8.GetString(ea.Body.ToArray());

            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine($"[PUSH EVENT] Асинхронне сповіщення за подією {ea.RoutingKey}: {payload}");
            Console.ResetColor();

            _channel.BasicAck(ea.DeliveryTag, false);
        };

        _channel.BasicConsume("gym.microservice.notifications", autoAck: false, consumer: consumer);
        return Task.CompletedTask;
    }
}