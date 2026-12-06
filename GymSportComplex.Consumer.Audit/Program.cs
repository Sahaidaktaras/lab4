using System;
using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

Console.Title = "Consumer 2 - СКУД Блокування";
Console.WriteLine(">>> Сервіс безпеки СКУД запущено...");

var factory = new ConnectionFactory
{
    Uri = new Uri("amqps://aockxmbv:idZSpySBVBflak5yWcWusOTTGTtfR25f@swallow.lmq.cloudamqp.com/aockxmbv")
};

using var connection = factory.CreateConnection();
using var channel = connection.CreateModel();

channel.ExchangeDeclare("gym.events.exchange", ExchangeType.Topic, durable: true);
channel.QueueDeclare("gym.turnstile.alerts", durable: true, exclusive: false, autoDelete: false);

// Фільтрація: слухаємо лише події завершення та заморозки
channel.QueueBind(queue: "gym.turnstile.alerts", exchange: "gym.events.exchange", routingKey: "*.expired");
channel.QueueBind(queue: "gym.turnstile.alerts", exchange: "gym.events.exchange", routingKey: "*.frozen");

var consumer = new EventingBasicConsumer(channel);
consumer.Received += (model, ea) =>
{
    var routingKey = ea.RoutingKey;
    var payload = Encoding.UTF8.GetString(ea.Body.ToArray());

    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"\n[ТРИГЕР СКУД ТУРНІКЕТА] Перехоплено подію: {routingKey}");
    Console.WriteLine($"КОМАНДА: Заблокувати турнікет! Дані: {payload}");
    Console.ResetColor();

    channel.BasicAck(ea.DeliveryTag, false);
};

channel.BasicConsume(queue: "gym.turnstile.alerts", autoAck: false, consumer: consumer);
Console.WriteLine("Очікування подій блокування (*.expired, *.frozen)...");
Console.ReadLine();