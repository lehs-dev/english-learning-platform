# Illustrative aggregate (not a universal order policy)

This example deliberately models only adding products and confirming an order. It has no EF mapping or application error wrapper; adapt those separately. Assumptions: positive quantities, distinct product per line, draft-only changes, nonempty confirmation. No claim about a real ordering business is implied.

```csharp
namespace Example.Domain.Orders;

public enum OrderStatus { Draft, Confirmed }

public sealed record OrderLine
{
    public Guid ProductId { get; }
    public int Quantity { get; }

    public OrderLine(Guid productId, int quantity)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("Product is required.", nameof(productId));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ProductId = productId;
        Quantity = quantity;
    }
}

public sealed record OrderConfirmed(Guid OrderId, DateTimeOffset OccurredAt);

public sealed class Order
{
    private readonly List<OrderLine> _lines = [];
    private readonly List<OrderConfirmed> _events = [];

    public Guid Id { get; private set; }
    public OrderStatus Status { get; private set; }
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();
    public IReadOnlyList<OrderConfirmed> Events => _events.AsReadOnly();

    private Order() { } // Reserved for rehydration; configure/test mapping separately.

    public static Order Create(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Order identity is required.", nameof(id));
        return new Order { Id = id, Status = OrderStatus.Draft };
    }

    public void AddLine(Guid productId, int quantity)
    {
        EnsureDraft();
        var line = new OrderLine(productId, quantity);
        if (_lines.Any(x => x.ProductId == productId))
            throw new InvalidOperationException("Product already exists in order.");
        _lines.Add(line);
    }

    public void Confirm(DateTimeOffset occurredAt)
    {
        EnsureDraft();
        if (_lines.Count == 0)
            throw new InvalidOperationException("Cannot confirm an empty order.");
        Status = OrderStatus.Confirmed;
        _events.Add(new OrderConfirmed(Id, occurredAt));
    }

    private void EnsureDraft()
    {
        if (Status != OrderStatus.Draft)
            throw new InvalidOperationException("Order is no longer a draft.");
    }
}
```

The snippet assumes standard SDK implicit usings. In a real app use explicit domain error types/results for predictable failures; do not map arbitrary `InvalidOperationException` to an HTTP conflict. An outbox implementation should snapshot events and acknowledge/clear them only after successful commit using the repository's event lifecycle. Test persistence round-trips and concurrent mutations; this sample alone does not implement either.
