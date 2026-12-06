using System.Text;
using System.Text.Json;
using GymSportComplex.Common.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

Console.Title = "Consumer 1 - Read Model (Проєкції)";
Console.WriteLine(">>> Запуск сервісу Проєкцій...");

var readModelDb = new Dictionary<Guid, SubscriptionView>();

var factory = new ConnectionFactory
{
    Uri = new Uri("amqps://aockxmbv:idZSpySBVBflak5yWcWusOTTGTtfR25f@swallow.lmq.cloudamqp.com/aockxmbv")
};
using var connection = factory.CreateConnection();
using var channel = connection.CreateModel();

channel.ExchangeDeclare("gym.events.exchange", ExchangeType.Topic, durable: true);
channel.QueueDeclare("gym.projections.queue", durable: true, exclusive: false, autoDelete: false);

// Підписка на ВСІ події абонементів через маску subscription.*
channel.QueueBind(queue: "gym.projections.queue", exchange: "gym.events.exchange", routingKey: "subscription.*");

var consumer = new EventingBasicConsumer(channel);
consumer.Received += (model, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
    var eventType = Encoding.UTF8.GetString((byte[])ea.BasicProperties.Headers["EventType"]);

    switch (eventType)
    {
        case nameof(SubscriptionPurchased):
            var p = JsonSerializer.Deserialize<SubscriptionPurchased>(json)!;
            readModelDb[p.SubscriptionId] = new SubscriptionView { Client = p.ClientName, Visits = p.TotalVisits, State = "ACTIVE" };
            Console.WriteLine($"[ReadModel +] Новий клієнт: {p.ClientName}, Візитів: {p.TotalVisits}");
            break;

        case nameof(VisitDeducted):
            var v = JsonSerializer.Deserialize<VisitDeducted>(json)!;
            if (readModelDb.TryGetValue(v.SubscriptionId, out var item))
            {
                item.Visits = v.RemainingVisits;
                Console.WriteLine($"[ReadModel ~] Списано візит. Залишилось: {item.Visits}");
            }
            break;

        case nameof(SubscriptionExpired):
            var exp = JsonSerializer.Deserialize<SubscriptionExpired>(json)!;
            if (readModelDb.TryGetValue(exp.SubscriptionId, out var expItem))
            {
                expItem.State = "EXPIRED";
                Console.WriteLine($"[ReadModel !] Абонемент {exp.SubscriptionId} ЗАКРИТО (EXPIRED)!");
            }
            break;
    }

    channel.BasicAck(ea.DeliveryTag, false);
};

channel.BasicConsume(queue: "gym.projections.queue", autoAck: false, consumer: consumer);
Console.WriteLine("Очікування подій...");
Console.ReadLine();

class SubscriptionView
{
    public string Client { get; set; } = "";
    public int Visits { get; set; }
    public string State { get; set; } = "";
}