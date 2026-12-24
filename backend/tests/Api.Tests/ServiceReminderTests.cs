using System.Net;
using System.Text.Json;
using static Api.Tests.TestHelpers;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class ServiceReminderTests(ApiFixture api)
{
    private static readonly DateOnly Today = Api.Common.TurkeyTime.Today(TimeProvider.System);

    [Fact]
    public async Task Vehicle_is_listed_when_its_service_is_near()
    {
        var client = await api.LoginAsync("usta");
        var (near, plate, _) = await CreateVehicleAsync(client);
        var (far, _, _) = await CreateVehicleAsync(client);
        var (none, _, _) = await CreateVehicleAsync(client);
        await PlanAsync(client, near, Today.AddDays(29), 130_000);
        await PlanAsync(client, far, Today.AddDays(32), null);

        var row = await FindAsync(client, near);
        Assert.Equal(plate, row!.Value.GetProperty("plate").GetString());
        Assert.Equal("Test Müşterisi", row.Value.GetProperty("customerName").GetString());
        Assert.Equal(130_000, row.Value.GetProperty("nextServiceKm").GetInt32());
        Assert.Null(await FindAsync(client, far));
        Assert.Null(await FindAsync(client, none));

        await PlanAsync(client, near, null, null);
        Assert.Null(await FindAsync(client, near));
    }

    [Fact]
    public async Task Delivery_saves_the_next_service_and_blank_keeps_the_old_one()
    {
        var client = await api.LoginAsync("kasiyer");
        var (url, _) = await CreateReadyOrderAsync(client, 100);
        var vehicleId = (await GetAsync(client, url)).GetProperty("vehicleId").GetGuid();
        var day = Today.AddDays(5);

        // Hatalı tarih teslimi de durdurur: borç yazılıp plan kaybolmaz.
        await SendAsync(client, HttpMethod.Post, $"{url}/delivery", new { nextService = new { date = Today.AddDays(-2) } }, HttpStatusCode.BadRequest);
        Assert.Equal("ready", (await GetAsync(client, url)).GetProperty("status").GetString());

        var order = await SendAsync(client, HttpMethod.Post, $"{url}/delivery", new { nextService = new { date = day, km = 90_000 } });
        Assert.Equal($"{day:yyyy-MM-dd}", order.GetProperty("nextServiceOn").GetString());
        Assert.NotNull(await FindAsync(client, vehicleId));

        // Araç dükkandayken listede görünmez.
        var second = await SendAsync(client, HttpMethod.Post, "/api/work-orders", new { vehicleId, complaint = "Lastik" }, HttpStatusCode.Created);
        var secondUrl = $"/api/work-orders/{second.GetProperty("id").GetGuid()}";
        Assert.Null(await FindAsync(client, vehicleId));

        await SendAsync(client, HttpMethod.Put, $"{secondUrl}/status", new { status = "ready" });
        await SendAsync(client, HttpMethod.Post, $"{secondUrl}/delivery", new { });
        Assert.Equal(90_000, (await FindAsync(client, vehicleId))!.Value.GetProperty("nextServiceKm").GetInt32());
    }

    [Fact]
    public async Task Vehicle_past_its_service_km_is_listed_before_the_date()
    {
        var client = await api.LoginAsync("kasiyer");
        var (vehicleId, _, _) = await CreateVehicleAsync(client);
        await PlanAsync(client, vehicleId, Today.AddDays(300), 100_000);
        foreach (var (km, listed) in new[] { (99_999, false), (100_000, true) })
        {
            var order = await SendAsync(client, HttpMethod.Post, "/api/work-orders", new { vehicleId, complaint = "Test", odometerKm = km }, HttpStatusCode.Created);
            var url = $"/api/work-orders/{order.GetProperty("id").GetGuid()}";
            await SendAsync(client, HttpMethod.Put, $"{url}/status", new { status = "ready" });
            await SendAsync(client, HttpMethod.Post, $"{url}/delivery", new { });
            Assert.Equal(listed, await FindAsync(client, vehicleId) is not null);
        }
    }

    [Fact]
    public async Task Reminded_mark_can_be_undone_and_is_cleared_by_a_new_plan()
    {
        var client = await api.LoginAsync("usta");
        var (vehicleId, _, _) = await CreateVehicleAsync(client);
        await MarkAsync(client, vehicleId, true, HttpStatusCode.Conflict); // plan yok

        await PlanAsync(client, vehicleId, Today.AddDays(3), null);
        await MarkAsync(client, vehicleId, true);
        Assert.Equal($"{Today:yyyy-MM-dd}", await RemindedOnAsync());
        await MarkAsync(client, vehicleId, false);
        Assert.Null(await RemindedOnAsync());

        await MarkAsync(client, vehicleId, true);
        await PlanAsync(client, vehicleId, Today.AddDays(3), null); // aynı plan: işaret kalır
        Assert.NotNull(await RemindedOnAsync());
        await PlanAsync(client, vehicleId, Today.AddDays(9), null);
        Assert.Null(await RemindedOnAsync());

        async Task<string?> RemindedOnAsync() =>
            (await FindAsync(client, vehicleId))!.Value.GetProperty("remindedOn").GetString();
    }

    [Fact]
    public async Task Upcoming_appointment_is_shown_and_cancelled_one_is_not()
    {
        var client = await api.LoginAsync("usta");
        var (vehicleId, _, _) = await CreateVehicleAsync(client);
        await PlanAsync(client, vehicleId, Today.AddDays(3), null);
        var day = Today.AddDays(2);
        var appointment = await SendAsync(client, HttpMethod.Post, "/api/appointments",
            new { vehicleId, scheduledOn = day, scheduledTime = "10:00:00", complaint = "Bakım" }, HttpStatusCode.Created);
        Assert.Equal($"{day:yyyy-MM-dd}", (await FindAsync(client, vehicleId))!.Value.GetProperty("appointmentOn").GetString());

        await SendAsync(client, HttpMethod.Post, $"/api/appointments/{appointment.GetProperty("id").GetGuid()}/cancellation", new { });
        Assert.Null((await FindAsync(client, vehicleId))!.Value.GetProperty("appointmentOn").GetString());
    }

    [Fact]
    public async Task Invalid_plans_are_rejected()
    {
        var client = await api.LoginAsync("usta");
        var (vehicleId, _, _) = await CreateVehicleAsync(client);
        await PlanAsync(client, vehicleId, null, 100_000, HttpStatusCode.BadRequest);
        await PlanAsync(client, vehicleId, Today.AddDays(-2), null, HttpStatusCode.BadRequest);
        await PlanAsync(client, vehicleId, Today.AddYears(6), null, HttpStatusCode.BadRequest);
        await PlanAsync(client, vehicleId, Today.AddDays(1), 0, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Other_shop_cannot_see_or_change_plans()
    {
        var client = await api.LoginAsync("patron");
        var (vehicleId, _, _) = await CreateVehicleAsync(client);
        await PlanAsync(client, vehicleId, Today.AddDays(3), null);
        var other = await api.LoginAsync("patron2");

        Assert.Null(await FindAsync(other, vehicleId));
        await PlanAsync(other, vehicleId, null, null, HttpStatusCode.NotFound);
        await MarkAsync(other, vehicleId, true, HttpStatusCode.NotFound);
        Assert.NotNull(await FindAsync(client, vehicleId));
    }

    private static Task PlanAsync(HttpClient client, Guid id, DateOnly? date, int? km, HttpStatusCode expected = HttpStatusCode.OK) =>
        SendAsync(client, HttpMethod.Put, $"/api/vehicles/{id}/next-service", new { date, km }, expected);

    private static Task MarkAsync(HttpClient client, Guid id, bool reminded, HttpStatusCode expected = HttpStatusCode.OK) =>
        SendAsync(client, HttpMethod.Put, $"/api/vehicles/{id}/service-reminder", new { reminded }, expected);

    private static async Task<JsonElement?> FindAsync(HttpClient client, Guid vehicleId) =>
        (await GetAsync(client, "/api/service-reminders")).EnumerateArray()
            .Where(r => r.GetProperty("vehicleId").GetGuid() == vehicleId)
            .Select(r => (JsonElement?)r)
            .SingleOrDefault();
}
