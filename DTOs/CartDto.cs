using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
namespace OrderService;
public sealed record CartDto(string CustomerId, List<CartLineDto> Items);
