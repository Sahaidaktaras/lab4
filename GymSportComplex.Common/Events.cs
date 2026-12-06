namespace GymSportComplex.Common.Events;

public interface IEvent
{
    Guid EventId { get; }
    DateTime Timestamp { get; }
}

public record SubscriptionPurchased(
    Guid SubscriptionId,
    Guid ClientId,
    string ClientName,
    string PassType,
    int TotalVisits,
    DateTime ValidUntil
) : IEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime Timestamp { get; } = DateTime.UtcNow;
}

public record VisitDeducted(
    Guid SubscriptionId,
    int RemainingVisits,
    string ZoneName,
    bool SimulateFailure = false
) : IEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime Timestamp { get; } = DateTime.UtcNow;
}

public record SubscriptionFrozen(
    Guid SubscriptionId,
    int FreezeDays,
    string Reason
) : IEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime Timestamp { get; } = DateTime.UtcNow;
}

public record SubscriptionExpired(
    Guid SubscriptionId,
    string ExpirationReason
) : IEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime Timestamp { get; } = DateTime.UtcNow;
}

public record TurnstileAccessRequest(
    Guid SubscriptionId,
    string ZoneName,
    int RemainingVisits,
    bool IsExpired,
    bool SimulateFailure
);

public record NotificationRequest(
    Guid SubscriptionId,
    string Message,
    string Type
);