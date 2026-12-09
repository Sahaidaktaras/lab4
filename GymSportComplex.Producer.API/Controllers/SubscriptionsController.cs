using System.Diagnostics;
using GymSportComplex.Common.Events;
using GymSportComplex.Producer.API.Domain;
using GymSportComplex.Producer.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace GymSportComplex.Producer.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SubscriptionsController : ControllerBase
{
    private static readonly Dictionary<Guid, List<IEvent>> EventStore = new();
    private readonly RabbitMqPublisher _publisher;
    private readonly IHttpClientFactory _httpClientFactory;

    public SubscriptionsController(RabbitMqPublisher publisher, IHttpClientFactory httpClientFactory)
    {
        _publisher = publisher;
        _httpClientFactory = httpClientFactory;
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        var result = EventStore.Select(kvp =>
        {
            var agg = new GymSubscriptionAggregate(kvp.Value);
            var created = kvp.Value.OfType<SubscriptionPurchased>().First();
            return new
            {
                Id = kvp.Key,
                ClientName = created.ClientName,
                PassType = created.PassType,
                RemainingVisits = agg.RemainingVisits,
                Status = agg.IsExpired ? "EXPIRED" : (agg.IsFrozen ? "FROZEN" : "ACTIVE")
            };
        });
        return Ok(result);
    }

    [HttpPost("purchase")]
    public IActionResult Purchase([FromBody] PurchaseDto dto)
    {
        var id = Guid.NewGuid();
        var aggregate = new GymSubscriptionAggregate(new List<IEvent>());
        aggregate.Purchase(id, dto.ClientId, dto.ClientName, dto.PassType, dto.Visits, dto.DaysValid);
        SaveAndPublish(id, aggregate);

        return Ok(new { SubscriptionId = id, Message = "Абонемент успішно створено" });
    }

    // СПОСІБ 1: Класична синхронна мікросервісна взаємодія (HTTP -> HTTP)
    [HttpPost("{id:guid}/deduct-classic")]
    public async Task<IActionResult> DeductClassic(Guid id, [FromQuery] string zone = "GYM", [FromQuery] bool simulateFailure = false)
    {
        var sw = Stopwatch.StartNew();
        if (!EventStore.TryGetValue(id, out var history))
            return NotFound(new { Error = "Абонемент не знайдено!" });

        var aggregate = new GymSubscriptionAggregate(history);
        try
        {
            aggregate.DeductVisit(zone, simulateFailure);

            var httpClient = _httpClientFactory.CreateClient();

            // 1. Синхронний виклик мікросервісу СКУД (AccessControl.API)
            var accessResponse = await httpClient.PostAsJsonAsync((Environment.GetEnvironmentVariable("Services__AccessControlUrl") ?? "http://localhost:5107") + "/api/turnstile/process-entry",
                new TurnstileAccessRequest(id, zone, aggregate.RemainingVisits, aggregate.IsExpired, simulateFailure));

            if (!accessResponse.IsSuccessStatusCode)
            {
                Activity.Current?.SetStatus(ActivityStatusCode.Error, "AccessControl Service Failure");
                return StatusCode(500, new { Error = "Помилка СКУД сервісу! Прохід заблоковано (Каскадний збій у класичному підході)." });
            }

            // 2. Синхронний виклик мікросервісу Сповіщень (Notification.API)
            await httpClient.PostAsJsonAsync((Environment.GetEnvironmentVariable("Services__NotificationUrl") ?? "http://localhost:5108") + "/api/notifications/send",
                new NotificationRequest(id, $"Клієнт пройшов у зону {zone}. Залишок: {aggregate.RemainingVisits}", "CLASSIC_REST"));

            // Зберігаємо події локально після успіху всіх синхронних викликів
            if (!EventStore.ContainsKey(id)) EventStore[id] = new List<IEvent>();
            EventStore[id].AddRange(aggregate.UncommittedEvents);
            aggregate.UncommittedEvents.Clear();

            sw.Stop();
            return Ok(new
            {
                Mode = "Classic Synchronous (HTTP)",
                LatencyMs = sw.ElapsedMilliseconds,
                RemainingVisits = aggregate.RemainingVisits,
                Status = aggregate.IsExpired ? "EXPIRED" : "ACTIVE",
                Message = "Синхронний прохід успішно виконано всіма сервісами"
            });
        }
        catch (Exception ex)
        {
            Activity.Current?.SetStatus(ActivityStatusCode.Error, ex.Message);
            return BadRequest(new { Error = ex.Message });
        }
    }

    // СПОСІБ 2: Подієво-орієнтована мікросервісна взаємодія (Event-Driven / RabbitMQ)
    [HttpPost("{id:guid}/deduct-event")]
    public IActionResult DeductEventDriven(Guid id, [FromQuery] string zone = "GYM", [FromQuery] bool simulateFailure = false)
    {
        var sw = Stopwatch.StartNew();
        if (!EventStore.TryGetValue(id, out var history))
            return NotFound(new { Error = "Абонемент не знайдено!" });

        var aggregate = new GymSubscriptionAggregate(history);
        try
        {
            aggregate.DeductVisit(zone, simulateFailure);
            SaveAndPublish(id, aggregate);

            sw.Stop();
            return Ok(new
            {
                Mode = "Event-Driven (RabbitMQ Choreography)",
                LatencyMs = sw.ElapsedMilliseconds,
                RemainingVisits = aggregate.RemainingVisits,
                Status = aggregate.IsExpired ? "EXPIRED" : "ACTIVE",
                Message = "Подію миттєво опубліковано в RabbitMQ! Суміжні мікросервіси обробляють її асинхронно."
            });
        }
        catch (Exception ex)
        {
            Activity.Current?.SetStatus(ActivityStatusCode.Error, ex.Message);
            return BadRequest(new { Error = ex.Message });
        }
    }

    private void SaveAndPublish(Guid id, GymSubscriptionAggregate aggregate)
    {
        if (!EventStore.ContainsKey(id))
            EventStore[id] = new List<IEvent>();

        foreach (var evt in aggregate.UncommittedEvents)
        {
            EventStore[id].Add(evt);
            _publisher.Publish(evt);
        }
        aggregate.UncommittedEvents.Clear();
    }
}

public record PurchaseDto(Guid ClientId, string ClientName, string PassType, int Visits, int DaysValid);