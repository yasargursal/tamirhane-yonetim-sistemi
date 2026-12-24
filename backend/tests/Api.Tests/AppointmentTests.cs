using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Tests.TestHelpers;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class AppointmentTests(ApiFixture api)
{
    // Türkiye'nin bugününden en az bir gün sonrası; testin çalıştığı saate bağlı değildir.
    private static readonly DateOnly Day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);

    [Fact]
    public async Task Appointments_are_listed_by_day_and_time()
    {
        var client = await api.LoginAsync("usta");
        var day = Day.AddDays(100); // başka testin kullanmadığı gün
        var late = await CreateAsync(client, day, "15:30:00");
        var early = await CreateAsync(client, day, "09:00:00");
        var sameTime = await CreateAsync(client, day, "15:30:00"); // başka araç, aynı saat: engellenmez
        await CreateAsync(client, day.AddDays(1), "08:00:00");

        var list = (await GetAsync(client, $"/api/appointments?from={day:yyyy-MM-dd}")).EnumerateArray().ToList();
        Assert.Equal([Id(early), Id(late), Id(sameTime)], list.Select(Id));
        Assert.Equal("expected", list[0].GetProperty("status").GetString());
        Assert.Equal("Test Müşterisi", list[0].GetProperty("customerName").GetString());

        var twoDays = await GetAsync(client, $"/api/appointments?from={day:yyyy-MM-dd}&to={day.AddDays(1):yyyy-MM-dd}");
        Assert.Equal(4, twoDays.GetArrayLength());
        await SendAsync(client, HttpMethod.Get, $"/api/appointments?from={day:yyyy-MM-dd}&to={day.AddDays(31):yyyy-MM-dd}", null, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Vehicle_gets_one_appointment_per_day_even_with_concurrent_requests()
    {
        var client = await api.LoginAsync("kasiyer");
        var (vehicleId, _, _) = await CreateVehicleAsync(client);

        var responses = await Task.WhenAll(Enumerable.Range(9, 5).Select(hour => client.PostAsJsonAsync("/api/appointments", Body(vehicleId, Day, $"{hour:00}:00:00"))));

        var created = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        // Başka güne alınabilir, ama dolu güne geri taşınamaz.
        var other = await SendAsync(client, HttpMethod.Post, "/api/appointments", Body(vehicleId, Day.AddDays(1)), HttpStatusCode.Created);
        await SendAsync(client, HttpMethod.Put, Url(other), Change(Day), HttpStatusCode.Conflict);

        // İptal edilen randevu günü boşaltır.
        var first = await created.Content.ReadFromJsonAsync<JsonElement>();
        await SendAsync(client, HttpMethod.Post, $"{Url(first)}/cancellation", new { reason = "Gelemiyor" });
        var moved = await SendAsync(client, HttpMethod.Put, Url(other), Change(Day));
        Assert.Equal($"{Day:yyyy-MM-dd}", moved.GetProperty("scheduledOn").GetString());
    }

    [Fact]
    public async Task Arrived_vehicle_gets_exactly_one_work_order()
    {
        var client = await api.LoginAsync("usta");
        var appointment = await CreateAsync(client, Day, "10:00:00");

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => client.PostAsync($"{Url(appointment)}/work-order", null)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        var orders = await Task.WhenAll(responses.Select(r => r.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Single(orders.Select(Id).Distinct());
        Assert.Equal("Fren sesi", orders[0].GetProperty("complaint").GetString());
        Assert.Equal("waiting", orders[0].GetProperty("status").GetString());

        var history = await GetAsync(client, $"/api/vehicles/by-plate/{appointment.GetProperty("plate").GetString()}");
        Assert.Equal(1, history.GetProperty("workOrders").GetArrayLength());

        // Araç geldikten sonra randevu değişmez.
        await SendAsync(client, HttpMethod.Put, Url(appointment), Change(Day), HttpStatusCode.Conflict);
        await SendAsync(client, HttpMethod.Post, $"{Url(appointment)}/cancellation", new { }, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Cancelled_appointment_cannot_become_a_work_order()
    {
        var client = await api.LoginAsync("kasiyer");
        var appointment = await CreateAsync(client, Day, "10:00:00");

        var cancelled = await SendAsync(client, HttpMethod.Post, $"{Url(appointment)}/cancellation", new { reason = " Gelmedi " });

        Assert.Equal("cancelled", cancelled.GetProperty("status").GetString());
        Assert.Equal("Gelmedi", cancelled.GetProperty("cancelReason").GetString());
        await SendAsync(client, HttpMethod.Post, $"{Url(appointment)}/work-order", null, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Past_days_and_missing_fields_are_rejected()
    {
        var client = await api.LoginAsync("kasiyer");
        var appointment = await CreateAsync(client, Day, "10:00:00");
        var vehicleId = appointment.GetProperty("vehicleId").GetGuid();
        var past = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-2);

        await SendAsync(client, HttpMethod.Post, "/api/appointments", Body(vehicleId, past), HttpStatusCode.BadRequest);
        await SendAsync(client, HttpMethod.Put, Url(appointment), Change(past), HttpStatusCode.BadRequest);
        await SendAsync(client, HttpMethod.Post, "/api/appointments", new { vehicleId, complaint = "Test" }, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Other_shop_cannot_see_or_change_appointments()
    {
        var client = await api.LoginAsync("patron");
        var appointment = await CreateAsync(client, Day, "10:00:00");
        var other = await api.LoginAsync("patron2");

        Assert.Equal(0, (await GetAsync(other, $"/api/appointments?from={Day:yyyy-MM-dd}")).GetArrayLength());
        await SendAsync(other, HttpMethod.Put, Url(appointment), Change(Day), HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Post, $"{Url(appointment)}/cancellation", new { }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Post, $"{Url(appointment)}/work-order", null, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Post, "/api/appointments",
            Body(appointment.GetProperty("vehicleId").GetGuid(), Day.AddDays(1)), HttpStatusCode.BadRequest);
    }

    private static async Task<JsonElement> CreateAsync(HttpClient client, DateOnly day, string time)
    {
        var (vehicleId, _, _) = await CreateVehicleAsync(client);
        return await SendAsync(client, HttpMethod.Post, "/api/appointments", Body(vehicleId, day, time), HttpStatusCode.Created);
    }

    private static object Body(Guid vehicleId, DateOnly day, string time = "10:00:00") =>
        new { vehicleId, scheduledOn = day, scheduledTime = time, complaint = "Fren sesi" };

    private static object Change(DateOnly day) => new { scheduledOn = day, scheduledTime = "11:00:00", complaint = "Fren sesi" };

    private static Guid Id(JsonElement e) => e.GetProperty("id").GetGuid();
    private static string Url(JsonElement appointment) => $"/api/appointments/{Id(appointment)}";
}
