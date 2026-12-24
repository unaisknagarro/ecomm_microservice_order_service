using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
namespace OrderService;
[ApiController]
public sealed class OrderServiceController(IService service) : ControllerBase {
 [HttpGet("/health")]
 public IResult Health() => service.Health();
 [HttpGet("/api/orders/{id}")]
 public Task<IResult> GetApiOrdersId2(string id) => service.GetApiOrdersId2(id);
 [HttpPost("/api/orders/checkout")]
 public Task<IResult> PostApiOrdersCheckout3(CheckoutRequest input) => service.PostApiOrdersCheckout3(input);
}
