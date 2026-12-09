using System.Text;
using System.Text.Json;
using GymSportComplex.Common.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = WebApplication.CreateBuilder(args);

// Реєструємо фоновий слухач черги RabbitMQ
builder.Services.AddHostedService<RabbitMqTurnstileWorker>();

var app = builder.Build();

// Синхронний REST-ендпоінт для класичного підходу
app.MapPost("/api/turnstile/process-entry", async (TurnstileAccessRequest req) =>
{
    await Task.Delay(80); // Імітація роботи апаратного затвора турнікета
    if (req.SimulateFailure)
    {
        throw new InvalidOperationException("Критичний збій апаратного контролера турнікета СКУД!");
    }
    return Results.Ok(new { GateStatus = "OPENED" });
});

app.Run(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://localhost:5107");

// --- Фоновий воркер для Event-Driven хореографії ---
public class RabbitMqTurnstileWorker : BackgroundService
{
    private readonly IConfiguration _config;
    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMqTurnstileWorker(IConfiguration config) => _config = config;

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Вставте сюди ваш URL із CloudAMQP, якщо конфігурація відрізняється
        var amqpUrl = _config["RabbitMqUrl"] ?? "amqps://aockxmbv:idZSpySBVBflak5yWcWusOTTGTtfR25f@swallow.lmq.cloudamqp.com/aockxmbv";
        var factory = new ConnectionFactory { Uri = new Uri(amqpUrl) };
        
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare("gym.events.exchange", ExchangeType.Topic, durable: true);
        _channel.QueueDeclare("gym.microservice.accesscontrol", durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind("gym.microservice.accesscontrol", "gym.events.exchange", "subscription.*");

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            await Task.Delay(60);

            if (ea.RoutingKey == "subscription.visit_deducted")
            {
                var evt = JsonSerializer.Deserialize<VisitDeducted>(json)!;
                if (evt.SimulateFailure)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[СКУД EVENT ERROR] Помилка обробки події турнікетом для {evt.SubscriptionId}!");
                    Console.ResetColor();
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine($"[СКУД EVENT] Турнікет зони {evt.ZoneName} відкрито! Залишок занять: {evt.RemainingVisits}");
                    Console.ResetColor();
                }
            }
            else if (ea.RoutingKey == "subscription.expired")
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[СКУД БЛОКУВАННЯ] Абонемент вичерпано. Картку заблоковано: {json}");
                Console.ResetColor();
            }

            _channel.BasicAck(ea.DeliveryTag, false);
        };

        _channel.BasicConsume("gym.microservice.accesscontrol", autoAck: false, consumer: consumer);
        return Task.CompletedTask;
    }
}