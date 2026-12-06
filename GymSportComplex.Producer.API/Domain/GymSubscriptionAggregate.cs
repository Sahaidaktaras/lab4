using GymSportComplex.Common.Events;

namespace GymSportComplex.Producer.API.Domain;

public class GymSubscriptionAggregate
{
    public Guid Id { get; private set; }
    public bool IsCreated { get; private set; }
    public bool IsFrozen { get; private set; }
    public bool IsExpired { get; private set; }
    public int RemainingVisits { get; private set; }

    public List<IEvent> UncommittedEvents { get; } = new();

    public GymSubscriptionAggregate(IEnumerable<IEvent> history)
    {
        foreach (var @event in history)
            Apply(@event);
    }

    public void Purchase(Guid id, Guid clientId, string clientName, string passType, int visits, int daysValid)
    {
        if (IsCreated) throw new InvalidOperationException("Абонемент вже існує!");
        if (visits <= 0) throw new ArgumentException("Кількість візитів має бути більше 0");

        var evt = new SubscriptionPurchased(id, clientId, clientName, passType, visits, DateTime.UtcNow.AddDays(daysValid));
        Apply(evt);
        UncommittedEvents.Add(evt);
    }

    public void DeductVisit(string zoneName, bool simulateFailure = false)
    {
        if (!IsCreated) throw new InvalidOperationException("Абонемент не знайдено!");
        if (IsExpired) throw new InvalidOperationException("Абонемент вичерпано! Доступ заборонено.");
        if (IsFrozen) throw new InvalidOperationException("Абонемент заморожено!");
        if (RemainingVisits <= 0) throw new InvalidOperationException("Немає доступних візитів!");

        int newBalance = RemainingVisits - 1;
        var evt = new VisitDeducted(Id, newBalance, zoneName, simulateFailure);
        Apply(evt);
        UncommittedEvents.Add(evt);

        if (newBalance == 0)
        {
            var expireEvt = new SubscriptionExpired(Id, "Всі тренування використано");
            Apply(expireEvt);
            UncommittedEvents.Add(expireEvt);
        }
    }

    public void Freeze(int days, string reason)
    {
        if (!IsCreated || IsExpired) throw new InvalidOperationException("Неможливо заморозити неактивний абонемент!");
        if (IsFrozen) throw new InvalidOperationException("Вже заморожено!");

        var evt = new SubscriptionFrozen(Id, days, reason);
        Apply(evt);
        UncommittedEvents.Add(evt);
    }

    private void Apply(IEvent @event)
    {
        switch (@event)
        {
            case SubscriptionPurchased e:
                Id = e.SubscriptionId;
                RemainingVisits = e.TotalVisits;
                IsCreated = true;
                IsFrozen = false;
                IsExpired = false;
                break;
            case VisitDeducted e:
                RemainingVisits = e.RemainingVisits;
                break;
            case SubscriptionFrozen:
                IsFrozen = true;
                break;
            case SubscriptionExpired:
                IsExpired = true;
                break;
        }
    }
}