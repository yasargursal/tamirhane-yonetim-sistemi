using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using static Api.Tests.TestHelpers;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class WorkOrderFlowTests(ApiFixture api)
{
    [Theory]
    [InlineData("34ABC123")]
    [InlineData("34 abc 123")]
    [InlineData("34-Abc-123")]
    public async Task Plate_search_returns_vehicle_history(string plate)
    {
        var client = await api.LoginAsync("usta");
        var result = await GetAsync(client, $"/api/vehicles/by-plate/{plate}");

        Assert.Equal("34ABC123", result.GetProperty("vehicle").GetProperty("plate").GetString());
        Assert.Equal("Ali Örnek", result.GetProperty("customer").GetProperty("fullName").GetString());
        var order = Assert.Single(result.GetProperty("workOrders").EnumerateArray());
        Assert.Equal("delivered", order.GetProperty("status").GetString());
        Assert.Equal(2900m, order.GetProperty("total").GetDecimal());
        Assert.Equal(3, order.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Same_plate_in_another_shop_has_its_own_history()
    {
        var result = await GetAsync(await api.LoginAsync("patron2"), "/api/vehicles/by-plate/34ABC123");

        Assert.Equal("Mehmet Hayali", result.GetProperty("customer").GetProperty("fullName").GetString());
        Assert.Equal(0, result.GetProperty("workOrders").GetArrayLength());
    }

    [Fact]
    public async Task Unknown_plate_gets_404()
    {
        var client = await api.LoginAsync("usta");
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/vehicles/by-plate/99YOK999")).StatusCode);
    }

    [Fact]
    public async Task Mechanic_can_run_the_whole_flow_for_a_new_vehicle()
    {
        var client = await api.LoginAsync("usta");
        var (vehicleId, plate, _) = await CreateVehicleAsync(client);
        var order = await SendAsync(client, HttpMethod.Post, "/api/work-orders",
            new { vehicleId, complaint = "Motor ısınıyor", odometerKm = 90_000 }, HttpStatusCode.Created);
        var url = $"/api/work-orders/{order.GetProperty("id").GetGuid()}";
        Assert.Equal("waiting", order.GetProperty("status").GetString());

        await SendAsync(client, HttpMethod.Put, $"{url}/status", new { status = "in_progress" });
        await SendAsync(client, HttpMethod.Post, $"{url}/labor", new { description = "Termostat değişimi", unitPrice = 1000.50m });
        var updated = await SendAsync(client, HttpMethod.Post, $"{url}/labor", new { description = "Yanlış satır", unitPrice = 333.33m, quantity = 1.5m });
        Assert.Equal(1500.50m, updated.GetProperty("total").GetDecimal()); // 1000,50 + 499,995 → 500,00

        var wrongItem = updated.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("description").GetString() == "Yanlış satır");
        await SendAsync(client, HttpMethod.Delete, $"{url}/items/{wrongItem.GetProperty("id").GetGuid()}", null);

        var history = await GetAsync(client, $"/api/vehicles/by-plate/{plate}");
        var saved = Assert.Single(history.GetProperty("workOrders").EnumerateArray());
        Assert.Equal("in_progress", saved.GetProperty("status").GetString());
        Assert.Equal(1000.50m, saved.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task Selling_the_vehicle_keeps_old_customer_on_old_order()
    {
        var client = await api.LoginAsync("kasiyer");
        var (vehicleId, plate, oldCustomerId) = await CreateVehicleAsync(client);
        await SendAsync(client, HttpMethod.Post, "/api/work-orders", new { vehicleId, complaint = "Bakım" }, HttpStatusCode.Created);

        var newCustomerId = await CreateCustomerAsync(client, "Yeni Sahip");
        await SendAsync(client, HttpMethod.Put, $"/api/vehicles/{vehicleId}", new { customerId = newCustomerId, plate });
        await SendAsync(client, HttpMethod.Post, "/api/work-orders", new { vehicleId, complaint = "Fren" }, HttpStatusCode.Created);

        var history = await GetAsync(client, $"/api/vehicles/by-plate/{plate}");
        Assert.Equal(newCustomerId, history.GetProperty("customer").GetProperty("id").GetGuid());
        Assert.Equal([newCustomerId, oldCustomerId],
            history.GetProperty("workOrders").EnumerateArray().Select(w => w.GetProperty("customerId").GetGuid()));

        // Müşteri sayfasında araç yeni sahibinde, eski iş emri eski sahibinde görünür.
        var seller = await GetAsync(client, $"/api/customers/{oldCustomerId}");
        Assert.Equal(0, seller.GetProperty("vehicles").GetArrayLength());
        Assert.Equal("Bakım", Assert.Single(seller.GetProperty("workOrders").EnumerateArray()).GetProperty("complaint").GetString());
        var buyer = await GetAsync(client, $"/api/customers/{newCustomerId}");
        Assert.Equal(plate, Assert.Single(buyer.GetProperty("vehicles").EnumerateArray()).GetProperty("plate").GetString());
        Assert.Equal("Fren", Assert.Single(buyer.GetProperty("workOrders").EnumerateArray()).GetProperty("complaint").GetString());

        // İş emrindeki telefon da o günkü müşterinin olmalı, yoksa yanlış kişi aranır.
        var oldCustomer = await GetAsync(client, $"/api/customers/{oldCustomerId}");
        await SendAsync(client, HttpMethod.Put, $"/api/customers/{oldCustomerId}",
            new { fullName = oldCustomer.GetProperty("fullName").GetString(), phone = "0500 000 00 77" });
        history = await GetAsync(client, $"/api/vehicles/by-plate/{plate}");
        Assert.Equal("0500 000 00 77", history.GetProperty("workOrders")[1].GetProperty("customerPhone").GetString());
        Assert.NotEqual("0500 000 00 77", history.GetProperty("workOrders")[0].GetProperty("customerPhone").GetString());
    }

    [Fact]
    public async Task Orders_opened_at_the_same_time_get_consecutive_numbers()
    {
        var client = await api.LoginAsync("kasiyer");
        var (vehicleId, _, _) = await CreateVehicleAsync(client);

        var orders = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ =>
            SendAsync(client, HttpMethod.Post, "/api/work-orders", new { vehicleId, complaint = "Eşzamanlı" }, HttpStatusCode.Created)));

        var numbers = orders.Select(o => o.GetProperty("number").GetInt32()).Order().ToArray();
        Assert.Equal(Enumerable.Range(numbers[0], 20), numbers);
    }

    [Fact]
    public async Task Status_history_shows_who_changed_what()
    {
        var mechanic = await api.LoginAsync("usta");
        var cashier = await api.LoginAsync("kasiyer");
        var (url, _) = await CreateWorkOrderAsync(mechanic);

        await SendAsync(mechanic, HttpMethod.Put, $"{url}/status", new { status = "in_progress" });
        await SendAsync(mechanic, HttpMethod.Put, $"{url}/status", new { status = "in_progress" }); // değişmedi, yazılmaz
        await SendAsync(cashier, HttpMethod.Post, $"{url}/delivery", new { }, HttpStatusCode.Conflict); // hazır değil, yazılmaz
        await SendAsync(mechanic, HttpMethod.Put, $"{url}/status", new { status = "ready" });
        await SendAsync(cashier, HttpMethod.Post, $"{url}/delivery", new { });

        var changes = (await GetAsync(mechanic, $"{url}/status-changes")).EnumerateArray()
            .Select(c => (c.GetProperty("newStatus").GetString(), c.GetProperty("userName").GetString()));
        Assert.Equal(
            [("delivered", "Demo Kasiyer"), ("ready", "Demo Usta"), ("in_progress", "Demo Usta"), ("waiting", "Demo Usta")],
            changes);

        var other = await api.LoginAsync("patron2");
        await SendAsync(other, HttpMethod.Get, $"{url}/status-changes", null, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Diagnosis_is_kept_apart_from_the_complaint()
    {
        var client = await api.LoginAsync("usta");
        var (url, _) = await CreateWorkOrderAsync(client);

        var saved = await SendAsync(client, HttpMethod.Put, url, new { complaint = "Ses geliyor", diagnosis = " Ön balata bitmiş " });
        Assert.Equal("Ses geliyor", saved.GetProperty("complaint").GetString());
        Assert.Equal("Ön balata bitmiş", saved.GetProperty("diagnosis").GetString());

        saved = await SendAsync(client, HttpMethod.Put, url, new { complaint = "Ses geliyor", diagnosis = "  " });
        Assert.Equal(JsonValueKind.Null, saved.GetProperty("diagnosis").ValueKind);
    }

    [Fact]
    public async Task List_can_be_searched_filtered_and_paged()
    {
        var client = await api.LoginAsync("kasiyer");
        var (vehicleId, plate, _) = await CreateVehicleAsync(client);
        var ids = new List<Guid>();
        for (var i = 0; i < 3; i++)
            ids.Insert(0, (await SendAsync(client, HttpMethod.Post, "/api/work-orders",
                new { vehicleId, complaint = $"İş {i}", estimatedDeliveryOn = "2030-01-15" }, HttpStatusCode.Created)).GetProperty("id").GetGuid());
        await SendAsync(client, HttpMethod.Put, $"/api/work-orders/{ids[0]}/status", new { status = "cancelled" });
        // 0,5 × 0,01 = 0,005 → listede de iş emrindeki gibi 0,01
        await SendAsync(client, HttpMethod.Post, $"/api/work-orders/{ids[1]}/labor", new { description = "A", unitPrice = 0.01, quantity = 0.5 });
        var detail = await SendAsync(client, HttpMethod.Post, $"/api/work-orders/{ids[1]}/labor", new { description = "B", unitPrice = 100 });

        async Task<JsonElement[]> ListAsync(string query) =>
            (await GetAsync(client, $"/api/work-orders?search={plate[..3]}%20{plate[3..]}{query}")).EnumerateArray().ToArray();
        static IEnumerable<Guid> Ids(JsonElement[] orders) => orders.Select(o => o.GetProperty("id").GetGuid());

        var all = await ListAsync("");
        Assert.Equal(ids, Ids(all));
        Assert.Equal(100.01m, all[1].GetProperty("total").GetDecimal());
        Assert.Equal(100.01m, detail.GetProperty("total").GetDecimal());
        Assert.Equal("2030-01-15", all[1].GetProperty("estimatedDeliveryOn").GetString());

        Assert.Equal([ids[0]], Ids(await ListAsync("&status=cancelled")));
        var firstPage = await ListAsync("&limit=2");
        Assert.Equal(ids[..2], Ids(firstPage));
        Assert.Equal(ids[2..], Ids(await ListAsync($"&limit=2&before={firstPage[^1].GetProperty("number").GetInt32()}")));

        var byNumber = await GetAsync(client, $"/api/work-orders?search={all[2].GetProperty("number").GetInt32()}");
        Assert.Contains(ids[2], Ids(byNumber.EnumerateArray().ToArray()));
        Assert.Equal(0, (await GetAsync(client, "/api/work-orders?search=boyle-biri-yok")).GetArrayLength());
    }

    [Fact]
    public async Task List_dates_follow_Turkey_and_include_the_last_day()
    {
        var client = await api.LoginAsync("kasiyer");
        var (vehicleId, plate, _) = await CreateVehicleAsync(client);
        var order = await SendAsync(client, HttpMethod.Post, "/api/work-orders", new { vehicleId, complaint = "Gece" }, HttpStatusCode.Created);
        var id = order.GetProperty("id").GetGuid();
        // UTC'de 31 Mart 22:00, Türkiye'de 1 Nisan 01:00
        await using (var scope = api.Factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<Api.Data.AppDbContext>().Database
                .ExecuteSqlAsync($"UPDATE work_orders SET created_at = '2026-03-31T22:00:00Z' WHERE id = {id}");

        async Task<int> CountAsync(string query) => (await GetAsync(client, $"/api/work-orders?search={plate}&{query}")).GetArrayLength();
        Assert.Equal(1, await CountAsync("from=2026-04-01&to=2026-04-01"));
        Assert.Equal(0, await CountAsync("to=2026-03-31"));
        Assert.Equal(0, await CountAsync("from=2026-04-02"));
    }

    [Fact]
    public async Task Order_knows_the_previous_odometer_and_a_lower_value_is_allowed()
    {
        var client = await api.LoginAsync("usta");
        var (vehicleId, _, _) = await CreateVehicleAsync(client);
        Task<JsonElement> OpenAsync(int? odometerKm) => SendAsync(client, HttpMethod.Post, "/api/work-orders",
            new { vehicleId, complaint = "Bakım", odometerKm }, HttpStatusCode.Created);

        Assert.Equal(JsonValueKind.Null, (await OpenAsync(120_000)).GetProperty("previousOdometerKm").ValueKind);
        await OpenAsync(null); // kilometresi yazılmamış iş emri atlanır
        var third = await OpenAsync(12_000);

        Assert.Equal(120_000, third.GetProperty("previousOdometerKm").GetInt32());
        Assert.Equal(12_000, third.GetProperty("odometerKm").GetInt32()); // yalnızca uyarılır, engellenmez
    }

    [Fact]
    public async Task Delivered_order_is_locked()
    {
        var client = await api.LoginAsync("patron");
        var history = await GetAsync(client, "/api/vehicles/by-plate/34ABC123");
        var order = history.GetProperty("workOrders")[0];
        var url = $"/api/work-orders/{order.GetProperty("id").GetGuid()}";
        var itemId = order.GetProperty("items")[0].GetProperty("id").GetGuid();

        await SendAsync(client, HttpMethod.Put, url, new { complaint = "Değişti" }, HttpStatusCode.Conflict);
        await SendAsync(client, HttpMethod.Put, $"{url}/status", new { status = "waiting" }, HttpStatusCode.Conflict);
        await SendAsync(client, HttpMethod.Post, $"{url}/labor", new { description = "Ek", unitPrice = 1 }, HttpStatusCode.Conflict);
        await SendAsync(client, HttpMethod.Delete, $"{url}/items/{itemId}", null, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Cancelled_order_cannot_be_reopened_and_delivery_is_not_a_status_change()
    {
        var client = await api.LoginAsync("patron");
        var (vehicleId, _, _) = await CreateVehicleAsync(client);
        var order = await SendAsync(client, HttpMethod.Post, "/api/work-orders", new { vehicleId, complaint = "Vazgeçti" }, HttpStatusCode.Created);
        var url = $"/api/work-orders/{order.GetProperty("id").GetGuid()}/status";

        await SendAsync(client, HttpMethod.Put, url, new { status = "delivered" }, HttpStatusCode.BadRequest);
        await SendAsync(client, HttpMethod.Put, url, new { status = "cancelled" });
        await SendAsync(client, HttpMethod.Put, url, new { status = "waiting" }, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task List_filters_by_status()
    {
        var client = await api.LoginAsync("usta");
        var orders = (await GetAsync(client, "/api/work-orders?status=in_progress&status=ready")).EnumerateArray().ToList();

        Assert.Contains(orders, o => o.GetProperty("plate").GetString() == "06XYZ456");
        Assert.All(orders, o => Assert.Contains(o.GetProperty("status").GetString(), new[] { "in_progress", "ready" }));
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/work-orders?status=bitti")).StatusCode);
    }

    [Fact]
    public async Task Duplicate_or_invalid_plate_is_rejected()
    {
        var client = await api.LoginAsync("usta");
        var customerId = await CreateCustomerAsync(client, "Plaka Deneme");

        await SendAsync(client, HttpMethod.Post, "/api/vehicles", new { customerId, plate = "06 xyz 456" }, HttpStatusCode.Conflict);
        string[] invalid = [" - ", "34 A*C 12", "82 ABC 123", "00 ABC 123", "34 123", "34 ABCD 12", "34 ABC 1", "34 A 123456", "ABC 123"];
        foreach (var plate in invalid)
            await SendAsync(client, HttpMethod.Post, "/api/vehicles", new { customerId, plate }, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("ışıl")]
    [InlineData("IŞIL")]
    [InlineData("işil")]
    [InlineData("0500111")]
    public async Task Customer_search_handles_turkish_letters_and_phone(string search)
    {
        var client = await api.LoginAsync("usta");
        var name = $"IŞIL Arama {Guid.NewGuid():N}";
        await SendAsync(client, HttpMethod.Post, "/api/customers", new { fullName = name, phone = "0500 111 00 00" }, HttpStatusCode.Created);

        var found = (await GetAsync(client, $"/api/customers?search={Uri.EscapeDataString(search)}")).EnumerateArray().ToList();

        Assert.Contains(found, c => c.GetProperty("fullName").GetString() == name);
        Assert.DoesNotContain(found, c => c.GetProperty("fullName").GetString() == "Ayşe Deneme");
    }

    [Fact]
    public async Task Other_shops_records_are_unreachable()
    {
        var own = await api.LoginAsync("patron");
        var (vehicleId, plate, customerId) = await CreateVehicleAsync(own);
        var order = await SendAsync(own, HttpMethod.Post, "/api/work-orders", new { vehicleId, complaint = "Gizli" }, HttpStatusCode.Created);
        var url = $"/api/work-orders/{order.GetProperty("id").GetGuid()}";
        var labor = await SendAsync(own, HttpMethod.Post, $"{url}/labor", new { description = "İşçilik", unitPrice = 100 });
        var itemId = labor.GetProperty("items")[0].GetProperty("id").GetGuid();
        var ownUserId = (await GetAsync(own, "/api/auth/me")).GetProperty("id").GetGuid();

        var other = await api.LoginAsync("patron2");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/customers/{customerId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/vehicles/by-plate/{plate}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(url)).StatusCode);
        Assert.Equal(0, (await GetAsync(other, "/api/work-orders")).GetArrayLength());

        await SendAsync(other, HttpMethod.Put, $"/api/customers/{customerId}", new { fullName = "X" }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Put, $"/api/vehicles/{vehicleId}", new { customerId, plate }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Put, url, new { complaint = "X" }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Put, $"{url}/status", new { status = "ready" }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Post, $"{url}/labor", new { description = "X", unitPrice = 1 }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Delete, $"{url}/items/{itemId}", null, HttpStatusCode.NotFound);

        // Kendi kaydını başka dükkanın kaydına bağlama denemeleri
        await SendAsync(other, HttpMethod.Post, "/api/vehicles", new { customerId, plate = "01DIS001" }, HttpStatusCode.BadRequest);
        await SendAsync(other, HttpMethod.Post, "/api/work-orders", new { vehicleId, complaint = "X" }, HttpStatusCode.BadRequest);
        var otherVehicleId = (await GetAsync(other, "/api/vehicles/by-plate/34ABC123")).GetProperty("vehicle").GetProperty("id").GetGuid();
        await SendAsync(other, HttpMethod.Post, "/api/work-orders",
            new { vehicleId = otherVehicleId, complaint = "X", assignedUserId = ownUserId }, HttpStatusCode.BadRequest);
    }

    // Yeni bir endpoint yanlışlıkla herkese açılırsa bu test düşer.
    [Fact]
    public void Only_health_login_and_api_document_are_public()
    {
        var publicRoutes = api.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => e.RoutePattern.RawText!)
            .Where(route => !route.StartsWith("/docs/")) // belge sayfası ve onun dosyaları
            .Order();

        Assert.Equal(["/api/auth/login", "/api/demo", "/health", "/openapi/{documentName}.json"], publicRoutes);
    }
}
