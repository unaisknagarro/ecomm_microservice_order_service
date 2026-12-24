using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
namespace OrderService;
public sealed class Order
{
    [BsonId, BsonRepresentation(BsonType.String)] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string CustomerId { get; set; } = "";
    public List<OrderLine> Items { get; set; } = [];
    [BsonRepresentation(BsonType.Decimal128)] public decimal Total { get; set; }
    public string Currency { get; set; } = "INR";
    public string Status { get; set; } = "Pending";
    public string PaymentStatus { get; set; } = "Pending";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
