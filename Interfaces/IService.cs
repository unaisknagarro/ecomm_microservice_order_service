using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
namespace OrderService;
public interface IService {
 IResult Health();
 Task<IResult> GetApiOrdersId2(string id);
 Task<IResult> PostApiOrdersCheckout3(CheckoutRequest input);
}
