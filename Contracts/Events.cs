namespace Contracts;

public record ProductChanged(int ProductId, string Name);       // created or updated
public record ProductDeleted(int ProductId);
public record ReviewStatsChanged(int ProductId, double AverageRating, int ReviewCount);
public record OrderLine(int ProductId, int Quantity);
public record OrderPaid(int OrderId, int UserId, List<OrderLine> Items);