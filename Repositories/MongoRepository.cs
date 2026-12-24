using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
namespace OrderService;
public sealed class MongoRepository(MongoContext context) : IRepository {
 public IMongoCollection<Order> orders => context.Database.GetCollection<Order>("Orders");
}
