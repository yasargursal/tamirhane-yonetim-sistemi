using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Api.Tests;

public static class TestHelpers
{
    public static async Task<JsonElement> GetAsync(HttpClient client, string url) =>
        await client.GetFromJsonAsync<JsonElement>(url);

    public static async Task<JsonElement> SendAsync(
        HttpClient client, HttpMethod method, string url, object? body, HttpStatusCode expected = HttpStatusCode.OK, Guid? key = null)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Idempotency-Key", (key ?? Guid.NewGuid()).ToString());
        if (body is not null) request.Content = JsonContent.Create(body);
        using var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(expected == response.StatusCode, $"{method} {url}: beklenen {expected}, gelen {response.StatusCode} {text}");
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    public static async Task<Guid> CreateCustomerAsync(HttpClient client, string fullName) =>
        (await SendAsync(client, HttpMethod.Post, "/api/customers", new { fullName }, HttpStatusCode.Created)).GetProperty("id").GetGuid();

    public static async Task<(Guid VehicleId, string Plate, Guid CustomerId)> CreateVehicleAsync(HttpClient client)
    {
        var customerId = await CreateCustomerAsync(client, "Test Müşterisi");
        var plate = $"34{Random.Shared.GetString("ABCDEFGHIJKLMNOPRSTUVYZ", 3)}{Random.Shared.Next(100, 99_999)}";
        var vehicle = await SendAsync(client, HttpMethod.Post, "/api/vehicles", new { customerId, plate, brand = "Test" }, HttpStatusCode.Created);
        return (vehicle.GetProperty("id").GetGuid(), plate, customerId);
    }

    public static async Task<Guid> CreatePartAsync(HttpClient client, decimal quantity, decimal salePrice = 100) =>
        (await SendAsync(client, HttpMethod.Post, "/api/parts",
            new { name = $"Test parçası {Guid.NewGuid():N}", unit = "adet", salePrice, initialQuantity = quantity },
            HttpStatusCode.Created)).GetProperty("id").GetGuid();

    /// <summary>Yeni müşteri ve araçla iş emri açar.</summary>
    public static async Task<(string Url, Guid CustomerId)> CreateWorkOrderAsync(HttpClient client)
    {
        var (vehicleId, _, customerId) = await CreateVehicleAsync(client);
        var order = await SendAsync(client, HttpMethod.Post, "/api/work-orders", new { vehicleId, complaint = "Test" }, HttpStatusCode.Created);
        return ($"/api/work-orders/{order.GetProperty("id").GetGuid()}", customerId);
    }

    /// <summary>Tutarı verilen kadar olan, teslime hazır iş emri.</summary>
    public static async Task<(string Url, Guid CustomerId)> CreateReadyOrderAsync(HttpClient client, decimal total)
    {
        var order = await CreateWorkOrderAsync(client);
        await SendAsync(client, HttpMethod.Post, $"{order.Url}/labor", new { description = "İşçilik", unitPrice = total });
        await SendAsync(client, HttpMethod.Put, $"{order.Url}/status", new { status = "ready" });
        return order;
    }
}
