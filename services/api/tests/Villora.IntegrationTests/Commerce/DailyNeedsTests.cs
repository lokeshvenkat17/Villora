using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Villora.Api.Identity;
using Villora.Api.Persistence;
using Villora.IntegrationTests.Support;
using Villora.Modules.Commerce.Domain;
using Villora.Modules.Geography.Domain;
using Villora.Modules.Geography.Import;
using Villora.Modules.Identity.Domain;
using Villora.Tests.Fixtures;

namespace Villora.IntegrationTests.Commerce;

/// <summary>
/// Daily Needs end to end over HTTP and PostgreSQL: a seller in synthetic mandal 8001, two agents there, one agent
/// elsewhere, and a customer. Every party signs in with the local fake provider.
/// </summary>
public sealed class DailyNeedsTests : IAsyncLifetime
{
    private const string Code = "246810";
    private static readonly Dictionary<string, string> Phones = new()
    {
        ["customer"] = "9000000101",
        ["seller"] = "9000000102",
        ["agent1"] = "9000000103",
        ["agent2"] = "9000000104",
        ["far-agent"] = "9000000105",
        ["other-seller"] = "9000000106",
    };

    private TestPostgres? _postgres;
    private string _cs = string.Empty;
    private Dictionary<string, string?>? _settings;
    private readonly List<WebApplicationFactory<Program>> _factories = [];
    private Guid _villageId;
    private Guid _sellerId;
    private Guid _riceId;
    private Guid _milkId;
    private readonly string _hashKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _postgres = await TestPostgres.StartAsync(Ct);
        if (_postgres is null)
        {
            return;
        }

        _cs = await _postgres.CreateDatabaseAsync(Ct);
        await using var db = Context();
        await db.Database.MigrateAsync(Ct);
        using var lgd = new SyntheticLgd();
        var snapshot = LgdSnapshotBuilder.Build(lgd.Write(), SyntheticLgd.StateCode);
        await ReferencePromoter.PromoteAsync(db, snapshot,
            new PromotionRequest(null, snapshot.Fingerprint, "test", "test", "corr"), TimeProvider.System, dryRun: false, Ct);

        var village = await db.Set<RevenueVillage>().SingleAsync(v => v.LgdCode == "700001", Ct);
        var farMandal = await db.Set<SubDistrict>().SingleAsync(m => m.LgdCode == "8003", Ct);
        _villageId = village.Id;
        var users = new Dictionary<string, Guid>();
        foreach (var subject in Phones.Keys)
        {
            var user = new User { Id = Guid.CreateVersion7(), DisplayName = subject, CreatedAt = DateTimeOffset.UtcNow, StatusChangedAt = DateTimeOffset.UtcNow };
            db.Add(user);
            db.Add(new ExternalIdentity { Id = Guid.CreateVersion7(), UserId = user.Id, Issuer = LocalFakeSignIn.Issuer, Subject = subject, CreatedAt = DateTimeOffset.UtcNow });
            db.Add(new Enrollment
            {
                Id = Guid.CreateVersion7(),
                Issuer = LocalFakeSignIn.Issuer,
                Subject = subject,
                DisplayName = subject,
                EnrolledBy = "test",
                Reason = "test",
                CreatedAt = DateTimeOffset.UtcNow,
                UserId = user.Id,
            });
            users[subject] = user.Id;
        }

        var seller = new Seller
        {
            Id = Guid.CreateVersion7(),
            UserId = users["seller"],
            ShopName = "Test Kirana",
            VillageId = village.Id,
            SubdistrictId = village.SubDistrictId,
            CommissionBasisPoints = 750,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        var otherSeller = new Seller
        {
            Id = Guid.CreateVersion7(),
            UserId = users["other-seller"],
            ShopName = "Other Shop",
            VillageId = village.Id,
            SubdistrictId = village.SubDistrictId,
            CommissionBasisPoints = 500,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.AddRange(seller, otherSeller);
        db.Add(new DeliveryAgent { Id = Guid.CreateVersion7(), UserId = users["agent1"], DisplayName = "Agent One", SubdistrictId = village.SubDistrictId, CreatedAt = DateTimeOffset.UtcNow });
        db.Add(new DeliveryAgent { Id = Guid.CreateVersion7(), UserId = users["agent2"], DisplayName = "Agent Two", SubdistrictId = village.SubDistrictId, CreatedAt = DateTimeOffset.UtcNow });
        db.Add(new DeliveryAgent { Id = Guid.CreateVersion7(), UserId = users["far-agent"], DisplayName = "Far Agent", SubdistrictId = farMandal.Id, CreatedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(Ct);
        _sellerId = seller.Id;

        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Villora"] = _cs,
            ["Geography:Publication:All"] = "true",
            ["Identity:TokenHashKey"] = _hashKey,
            ["Identity:LocalFake:Enabled"] = "true",
        };
        var i = 0;
        foreach (var (subject, phone) in Phones)
        {
            settings[$"Identity:LocalFake:Personas:{i}:Phone"] = phone;
            settings[$"Identity:LocalFake:Personas:{i}:Code"] = Code;
            settings[$"Identity:LocalFake:Personas:{i}:Subject"] = subject;
            i++;
        }

        _settings = settings;

        // The seller lists products through the API.
        using var sellerClient = await SignInAsync("seller");
        _riceId = Id(await SendOkAsync(sellerClient, HttpMethod.Post, "/api/v1/seller/products",
            new { name = "Sona Masoori rice", unit = "1 kg", category = "groceries", pricePaise = 6500L, available = true }, HttpStatusCode.Created));
        _milkId = Id(await SendOkAsync(sellerClient, HttpMethod.Post, "/api/v1/seller/products",
            new { name = "Milk", unit = "500 ml", category = "dairy", pricePaise = 3000L, available = true }, HttpStatusCode.Created));
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var factory in _factories)
        {
            await factory.DisposeAsync();
        }

        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }

    private VilloraDbContext Context() =>
        new(new DbContextOptionsBuilder<VilloraDbContext>()
            .UseNpgsql(_cs, o => o.MigrationsAssembly(typeof(VilloraDbContext).Assembly.GetName().Name)).Options);

    private async Task<HttpClient> SignInAsync(string subject)
    {
        // Each sign-in gets its own API instance: per-number code limits are in memory, sessions are in PostgreSQL.
        var client = NewFactory().CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        using var start = await client.PostAsJsonAsync("/api/v1/auth/otp/challenges", new { phone = Phones[subject] }, Ct);
        var id = (await Json(start)).GetProperty("challengeId").GetString();
        using var verify = await client.PostAsJsonAsync($"/api/v1/auth/otp/challenges/{id}/verify", new { otp = Code }, Ct);
        var proof = (await Json(verify)).GetProperty("externalToken").GetString();
        using var exchange = await client.PostAsJsonAsync("/api/v1/auth/external/exchange", new { externalToken = proof }, Ct);
        Assert.Equal(HttpStatusCode.OK, exchange.StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await Json(exchange)).GetProperty("accessToken").GetString());
        return client;
    }

    private WebApplicationFactory<Program> NewFactory()
    {
        if (_settings is null)
        {
            Assert.Skip(TestPostgres.SkipReason);
        }

        var settings = _settings;
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(settings)));
        _factories.Add(factory);
        return factory;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return doc.RootElement.Clone();
    }

    private static Guid Id(JsonElement e) => e.GetProperty("id").GetGuid();

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, object? body = null, string? idempotencyKey = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (idempotencyKey is not null)
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        return await client.SendAsync(request, Ct);
    }

    private static async Task<JsonElement> SendOkAsync(
        HttpClient client, HttpMethod method, string path, object? body = null, HttpStatusCode expected = HttpStatusCode.OK, string? idempotencyKey = null)
    {
        using var response = await SendAsync(client, method, path, body, idempotencyKey);
        Assert.True(expected == response.StatusCode, $"{method} {path}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync(Ct)}");
        return await Json(response);
    }

    private object OrderBody(int riceQuantity = 2) => new
    {
        sellerId = _sellerId,
        villageId = _villageId,
        items = new[] { new { productId = _riceId, quantity = riceQuantity }, new { productId = _milkId, quantity = 1 } },
        deliveryAddress = "House 4, Temple Street",
        contactPhone = "9000000101",
        note = "Ring the bell",
    };

    [Fact]
    public async Task An_order_goes_from_placed_to_delivered_with_server_prices_and_commission()
    {
        using var customer = await SignInAsync("customer");
        var sellers = await SendOkAsync(customer, HttpMethod.Get, $"/api/v1/daily-needs/sellers?villageId={_villageId}");
        Assert.Contains(sellers.GetProperty("items").EnumerateArray(), s => s.GetProperty("shopName").GetString() == "Test Kirana");

        var key = Guid.NewGuid().ToString("N");
        var placed = await SendOkAsync(customer, HttpMethod.Post, "/api/v1/orders", OrderBody(), HttpStatusCode.Created, key);
        Assert.Equal("placed", placed.GetProperty("status").GetString());
        Assert.Equal(2 * 6500 + 3000, placed.GetProperty("totalPaise").GetInt64());

        // The same request again returns the same order.
        var replay = await SendOkAsync(customer, HttpMethod.Post, "/api/v1/orders", OrderBody(), HttpStatusCode.Created, key);
        Assert.Equal(Id(placed), Id(replay));

        using var seller = await SignInAsync("seller");
        var orderId = Id(placed);
        await SendOkAsync(seller, HttpMethod.Post, $"/api/v1/seller/orders/{orderId}/accept");

        // Agents see the order without the address until they claim it; only one claim wins.
        using var agent1 = await SignInAsync("agent1");
        using var agent2 = await SignInAsync("agent2");
        var available = await SendOkAsync(agent1, HttpMethod.Get, "/api/v1/agent/orders/available");
        var listed = Assert.Single(available.GetProperty("items").EnumerateArray());
        Assert.Equal(string.Empty, listed.GetProperty("deliveryAddress").GetString());
        Assert.Equal(string.Empty, listed.GetProperty("contactPhone").GetString());
        var claimed = await SendOkAsync(agent1, HttpMethod.Post, $"/api/v1/agent/orders/{orderId}/claim");
        Assert.Equal("House 4, Temple Street", claimed.GetProperty("deliveryAddress").GetString());
        using (var lost = await SendAsync(agent2, HttpMethod.Post, $"/api/v1/agent/orders/{orderId}/claim"))
        {
            Assert.True(lost.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Conflict);
        }

        using (var wrongAmount = await SendAsync(agent1, HttpMethod.Post, $"/api/v1/agent/orders/{orderId}/deliver", new { method = "cash", collectedPaise = 100L }))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, wrongAmount.StatusCode);
        }

        var delivered = await SendOkAsync(agent1, HttpMethod.Post, $"/api/v1/agent/orders/{orderId}/deliver", new { method = "upi", collectedPaise = 16000L });
        Assert.Equal("delivered", delivered.GetProperty("status").GetString());
        Assert.Equal(1200, delivered.GetProperty("commissionPaise").GetInt64()); // 7.5% of ₹160

        var mine = await SendOkAsync(customer, HttpMethod.Get, $"/api/v1/orders/{orderId}");
        Assert.Equal(
            ["placed", "accepted", "out_for_delivery", "delivered"],
            mine.GetProperty("history").EnumerateArray().Select(h => h.GetProperty("status").GetString()).ToArray());

        await using var db = Context();
        var order = await db.Set<Order>().SingleAsync(o => o.Id == orderId, Ct);
        Assert.Equal("upi", order.PaymentMethod);
        Assert.Equal("+919000000101", order.ContactPhone);
    }

    [Fact]
    public async Task Roles_and_scope_are_enforced_on_the_server()
    {
        using var customer = await SignInAsync("customer");
        var placed = await SendOkAsync(customer, HttpMethod.Post, "/api/v1/orders", OrderBody(1), HttpStatusCode.Created, Guid.NewGuid().ToString("N"));
        var orderId = Id(placed);

        using (var notSeller = await SendAsync(customer, HttpMethod.Post, $"/api/v1/seller/orders/{orderId}/accept"))
        {
            Assert.Equal(HttpStatusCode.Forbidden, notSeller.StatusCode);
        }

        using (var notAgent = await SendAsync(customer, HttpMethod.Get, "/api/v1/agent/orders/available"))
        {
            Assert.Equal(HttpStatusCode.Forbidden, notAgent.StatusCode);
        }

        using var otherSeller = await SignInAsync("other-seller");
        using (var foreign = await SendAsync(otherSeller, HttpMethod.Post, $"/api/v1/seller/orders/{orderId}/accept"))
        {
            Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        }

        Assert.Empty((await SendOkAsync(otherSeller, HttpMethod.Get, "/api/v1/seller/orders")).GetProperty("items").EnumerateArray());

        using var seller = await SignInAsync("seller");
        await SendOkAsync(seller, HttpMethod.Post, $"/api/v1/seller/orders/{orderId}/accept");
        using var farAgent = await SignInAsync("far-agent");
        Assert.Empty((await SendOkAsync(farAgent, HttpMethod.Get, "/api/v1/agent/orders/available")).GetProperty("items").EnumerateArray());
        using (var farClaim = await SendAsync(farAgent, HttpMethod.Post, $"/api/v1/agent/orders/{orderId}/claim"))
        {
            Assert.Equal(HttpStatusCode.NotFound, farClaim.StatusCode);
        }

        // Accepted orders can no longer be cancelled by the customer.
        using (var lateCancel = await SendAsync(customer, HttpMethod.Post, $"/api/v1/orders/{orderId}/cancel"))
        {
            Assert.Equal(HttpStatusCode.Conflict, lateCancel.StatusCode);
        }

        using var anonymous = NewFactory().CreateClient();
        using (var noSession = await SendAsync(anonymous, HttpMethod.Get, "/api/v1/orders"))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, noSession.StatusCode);
        }
    }

    [Fact]
    public async Task Invalid_orders_are_refused_and_cancel_works_before_acceptance()
    {
        using var customer = await SignInAsync("customer");
        using (var noKey = await SendAsync(customer, HttpMethod.Post, "/api/v1/orders", OrderBody()))
        {
            Assert.Equal(HttpStatusCode.BadRequest, noKey.StatusCode);
        }

        var badPhone = new { sellerId = _sellerId, villageId = _villageId, items = new[] { new { productId = _riceId, quantity = 1 } }, deliveryAddress = "House 4", contactPhone = "12" };
        using (var invalid = await SendAsync(customer, HttpMethod.Post, "/api/v1/orders", badPhone, Guid.NewGuid().ToString("N")))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
        }

        var tooMany = new { sellerId = _sellerId, villageId = _villageId, items = new[] { new { productId = _riceId, quantity = 100 } }, deliveryAddress = "House 4", contactPhone = "9000000101" };
        using (var quantity = await SendAsync(customer, HttpMethod.Post, "/api/v1/orders", tooMany, Guid.NewGuid().ToString("N")))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, quantity.StatusCode);
        }

        var placed = await SendOkAsync(customer, HttpMethod.Post, "/api/v1/orders", OrderBody(1), HttpStatusCode.Created, Guid.NewGuid().ToString("N"));
        var cancelled = await SendOkAsync(customer, HttpMethod.Post, $"/api/v1/orders/{Id(placed)}/cancel");
        Assert.Equal("cancelled", cancelled.GetProperty("status").GetString());

        // A product the seller makes unavailable can no longer be ordered.
        using var seller = await SignInAsync("seller");
        var products = (await SendOkAsync(seller, HttpMethod.Get, "/api/v1/seller/products")).GetProperty("items").EnumerateArray().ToList();
        var milk = products.Single(p => p.GetProperty("name").GetString() == "Milk");
        await SendOkAsync(seller, HttpMethod.Put, $"/api/v1/seller/products/{Id(milk)}",
            new { name = "Milk", unit = "500 ml", category = "dairy", pricePaise = 3000L, available = false, version = milk.GetProperty("version").GetInt64() });
        using (var unavailable = await SendAsync(customer, HttpMethod.Post, "/api/v1/orders", OrderBody(1), Guid.NewGuid().ToString("N")))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, unavailable.StatusCode);
        }

        await SendOkAsync(seller, HttpMethod.Put, $"/api/v1/seller/products/{Id(milk)}",
            new { name = "Milk", unit = "500 ml", category = "dairy", pricePaise = 3000L, available = true, version = milk.GetProperty("version").GetInt64() + 1 });
    }
}
