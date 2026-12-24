using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
namespace OrderService;
public sealed class OrderServiceLogic(IRepository repository, IHttpClientFactory factory, ILogger<OrderServiceLogic> logger) : IService {
 private IMongoCollection<Order> orders => repository.orders;
 public IResult Health() => Results.Ok(new { service = "order", status = "healthy" });
 public async Task<IResult> GetApiOrdersId2(string id) {
    var order = await orders.Find(x => x.Id == id).FirstOrDefaultAsync();
    return order is null ? Results.NotFound() : Results.Ok(order);
}
 public async Task<IResult> PostApiOrdersCheckout3(CheckoutRequest input) {
    var cartClient = factory.CreateClient("cart");
    var cart = await cartClient.GetFromJsonAsync<CartDto>($"/api/carts/{Uri.EscapeDataString(input.CustomerId)}");
    if (cart is null || cart.Items.Count == 0) return Results.BadRequest("Cart is empty.");

    var order = new Order { CustomerId = input.CustomerId, Status = "Pending" };
    decimal total = 0;
    var inventoryClient = factory.CreateClient("inventory");
    var pricingClient = factory.CreateClient("pricing");
    var reserved = new List<ReservationDto>();

    try
    {
        foreach (var line in cart.Items)
        {
            var price = await pricingClient.GetFromJsonAsync<PriceDto>($"/api/prices/{Uri.EscapeDataString(line.ProductId)}");
            if (price is null) throw new InvalidOperationException($"Price missing for {line.ProductId}.");
            var reservationResponse = await inventoryClient.PostAsJsonAsync("/api/inventory/reservations",
                new { productId = line.ProductId, quantity = line.Quantity, orderId = order.Id });
            if (!reservationResponse.IsSuccessStatusCode)
                throw new InvalidOperationException($"Could not reserve inventory for {line.ProductId}: {await reservationResponse.Content.ReadAsStringAsync()}");
            var reservation = await reservationResponse.Content.ReadFromJsonAsync<ReservationDto>();
            if (reservation is not null) reserved.Add(reservation);
            order.Items.Add(new OrderLine(line.ProductId, line.Quantity, price.Amount, price.Currency));
            total += price.Amount * line.Quantity;
        }

        var currency = order.Items.Select(x => x.Currency).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (currency.Length != 1) throw new InvalidOperationException("All items in an order must use the same currency.");

        var paymentResponse = await factory.CreateClient("payment").PostAsJsonAsync("/api/payments",
            new { orderId = order.Id, amount = total, currency = currency[0] });
        if (!paymentResponse.IsSuccessStatusCode)
            throw new InvalidOperationException("Payment authorization failed: " + await paymentResponse.Content.ReadAsStringAsync());

        order.Total = total;
        order.Currency = currency[0];
        order.Status = "Confirmed";
        order.PaymentStatus = "Authorized";
        await orders.InsertOneAsync(order);

        try
        {
            await factory.CreateClient("notification").PostAsJsonAsync("/api/notifications",
                new { eventType = "OrderConfirmed", recipient = input.CustomerId, message = $"Order {order.Id} confirmed for {total} {order.Currency}." });
        }
        catch (Exception ex) { logger.LogWarning(ex, "Order confirmed but notification delivery failed."); }

        try { using var cleared = await cartClient.DeleteAsync($"/api/carts/{Uri.EscapeDataString(input.CustomerId)}"); cleared.EnsureSuccessStatusCode(); } catch (Exception ex) { logger.LogWarning(ex, "Order confirmed but cart cleanup failed."); }
        return Results.Ok(order);
    }
    catch (Exception ex)
    {
        foreach (var reservation in reserved)
        {
            try { await inventoryClient.PostAsync($"/api/inventory/reservations/{reservation.Id}/release", null); }
            catch (Exception releaseEx) { logger.LogError(releaseEx, "Failed to release reservation {ReservationId}", reservation.Id); }
        }
        logger.LogWarning(ex, "Checkout failed for customer {CustomerId}", input.CustomerId);
        return Results.Problem(ex.Message, statusCode: 409);
    }
}
}
