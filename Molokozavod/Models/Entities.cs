namespace Molokozavod.Models;

public sealed record Product(int Id, string Name, int ShelfLifeHours, bool IsRawMaterial, decimal StockQuantity);
public sealed record Status(int Id, string Name);
public sealed record Batch(int Id, int ProductId, string ProductName, int StatusId, string StatusName, DateTime ProductionDateTime, decimal RawQuantity, decimal Volume, int ShelfLifeHours);
public sealed record RawOption(int BatchId, string ProductName, decimal AvailableQuantity, string StatusName);
public sealed record BatchCreateRequest(int ProductId, int RawBatchId, decimal RawQuantity);
