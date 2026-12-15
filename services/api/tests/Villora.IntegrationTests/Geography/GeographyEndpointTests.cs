using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Villora.Api.Persistence;
using Villora.IntegrationTests.Support;
using Villora.Modules.Geography.Import;
using Villora.Tests.Fixtures;

namespace Villora.IntegrationTests.Geography;

/// <summary>
/// The public geography reads over a promoted synthetic reference, through the real HTTP pipeline and PostgreSQL.
/// Synthetic data: duplicate "Testpadu" villages in mandal 8001, Telugu and Latin local names, a village with two
/// gram panchayats (700002) and one with none (700004).
/// </summary>
public sealed class GeographyEndpointTests : IAsyncLifetime
{
    private TestPostgres? _postgres;
    private WebApplicationFactory<Program>? _factory;
    private HttpClient? _client;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _postgres = await TestPostgres.StartAsync(Ct);
        if (_postgres is null)
        {
            return;
        }

        var cs = await PromotedDatabaseAsync(_postgres);
        _factory = Factory(cs);
        _client = _factory.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        _client?.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }

    private HttpClient Client => _client ?? throw Skip();

    private static InvalidOperationException Skip()
    {
        Assert.Skip(TestPostgres.SkipReason);
        return new InvalidOperationException();
    }

    [Fact]
    public async Task Browsing_walks_state_district_mandal_village_with_codes_parents_and_source()
    {
        var states = await GetPageAsync("/api/v1/geography/states");
        var state = Assert.Single(states.Items);
        Assert.Equal("28", state.GetProperty("officialCode").GetString());
        Assert.Equal("state", state.GetProperty("kind").GetString());
        var reference = state.GetProperty("reference");
        Assert.Equal("IN-28", reference.GetProperty("scope").GetString());
        Assert.Equal(1, reference.GetProperty("revisionSequence").GetInt64());
        Assert.Equal("Local Government Directory (LGD)", reference.GetProperty("publisher").GetString());

        var districts = await GetPageAsync($"/api/v1/geography/states/{Id(state)}/districts");
        Assert.Equal(["9001", "9002"], Codes(districts.Items));

        var mandals = await GetPageAsync($"/api/v1/geography/districts/{Id(districts.Items[0])}/subdistricts");
        Assert.Equal(["8001", "8002"], Codes(mandals.Items));
        Assert.Equal("subdistrict", mandals.Items[0].GetProperty("unitType").GetString());
        Assert.Equal("mandal", mandals.Items[0].GetProperty("localTerm").GetString());

        var villages = await GetPageAsync($"/api/v1/geography/subdistricts/{Id(mandals.Items[0])}/villages");
        Assert.Equal(2, villages.Items.Count);
        Assert.False(villages.HasMore);
        foreach (var v in villages.Items)
        {
            // Same official name, different identities, distinguished by code and parents.
            Assert.Equal("Testpadu", v.GetProperty("officialName").GetString());
            Assert.Equal("Test Mandal One", v.GetProperty("subdistrict").GetProperty("officialName").GetString());
            Assert.Equal("Test District A", v.GetProperty("district").GetProperty("officialName").GetString());
            Assert.Equal("Inhabitant", v.GetProperty("lgdStatus").GetString());
            Assert.False(v.GetProperty("previewActive").GetBoolean());
        }

        Assert.Equal(new HashSet<string> { "700001", "700002" }, Codes(villages.Items).ToHashSet());
        Assert.NotEqual(Id(villages.Items[0]), Id(villages.Items[1]));
    }

    [Fact]
    public async Task Telugu_uses_the_local_name_only_when_it_is_in_telugu_script_and_marks_fallbacks()
    {
        var hits = await GetPageAsync("/api/v1/villages/search?q=testpadu", "te-IN,te;q=0.9");

        var telugu = hits.Items.Single(v => v.GetProperty("officialCode").GetString() == "700001");
        // Shown exactly as published, including the zero-width non-joiner.
        Assert.Equal("టెస్ట్\u200Cపాడు", telugu.GetProperty("displayName").GetString());
        Assert.Equal("te", telugu.GetProperty("nameLanguage").GetString());
        Assert.False(telugu.GetProperty("usedLanguageFallback").GetBoolean());

        var fallback = hits.Items.Single(v => v.GetProperty("officialCode").GetString() == "700002");
        Assert.Equal("Testpadu", fallback.GetProperty("displayName").GetString());
        Assert.Equal("en", fallback.GetProperty("nameLanguage").GetString());
        Assert.True(fallback.GetProperty("usedLanguageFallback").GetBoolean());

        // District B's local name is Latin text, so it is not shown as a Telugu name.
        var state = Assert.Single((await GetPageAsync("/api/v1/geography/states", "te")).Items);
        var districts = await GetPageAsync($"/api/v1/geography/states/{Id(state)}/districts", "te");
        Assert.Equal("టెస్ట్ ఎ", districts.Items[0].GetProperty("displayName").GetString());
        Assert.Equal("Test District B", districts.Items[1].GetProperty("displayName").GetString());
        Assert.True(districts.Items[1].GetProperty("usedLanguageFallback").GetBoolean());

        // English is the official name, never a fallback.
        var english = await GetPageAsync("/api/v1/villages/search?q=testpadu", "en");
        Assert.All(english.Items, v => Assert.False(v.GetProperty("usedLanguageFallback").GetBoolean()));
    }

    [Fact]
    public async Task Gram_panchayat_coverage_can_be_several_or_none_and_is_not_inferred()
    {
        var several = await VillageByCodeAsync("700002");
        var gps = await GetPageAsync($"/api/v1/villages/{Id(several)}/gram-panchayats");
        Assert.Equal(["500001", "500002"], Codes(gps.Items));
        Assert.All(gps.Items, g =>
        {
            Assert.Equal("gramPanchayat", g.GetProperty("bodyType").GetString());
            Assert.Equal("unknown", g.GetProperty("extent").GetString());
        });

        var unmapped = await VillageByCodeAsync("700004");
        var none = await GetPageAsync($"/api/v1/villages/{Id(unmapped)}/gram-panchayats");
        Assert.Empty(none.Items);

        var detail = await GetJsonAsync($"/api/v1/villages/{Id(unmapped)}");
        Assert.Equal(0, detail.GetProperty("governanceCoverage").GetArrayLength());
        Assert.Equal("Testnagar (Ct)", detail.GetProperty("officialName").GetString());
        Assert.Equal("Test District B", detail.GetProperty("district").GetProperty("officialName").GetString());
        Assert.Equal("Test Mandal Three", detail.GetProperty("subdistrict").GetProperty("officialName").GetString());
        Assert.Equal("28", detail.GetProperty("state").GetProperty("officialCode").GetString());
        Assert.Equal("mandal", detail.GetProperty("subdistrictLocalTerm").GetString());
        Assert.Equal("IN-28", detail.GetProperty("source").GetProperty("scope").GetString());
        Assert.False(detail.GetProperty("previewActive").GetBoolean());
    }

    [Fact]
    public async Task Search_matches_local_script_and_exact_codes_and_respects_parent_filters()
    {
        // The stored name contains a zero-width non-joiner; queries match with or without one.
        foreach (var q in new[] { "టెస్ట్పా", "టెస్ట్\u200Cపా" })
        {
            var byTelugu = await GetPageAsync("/api/v1/villages/search?q=" + Uri.EscapeDataString(q));
            Assert.Equal(["700001"], Codes(byTelugu.Items));
        }

        var byCode = await GetPageAsync("/api/v1/villages/search?q=700005");
        Assert.Equal(["700005"], Codes(byCode.Items));

        var all = await GetPageAsync("/api/v1/villages/search?q=test");
        Assert.Equal(5, all.Items.Count);

        var mandalOne = all.Items.First(v => v.GetProperty("officialCode").GetString() == "700001")
            .GetProperty("subdistrict").GetProperty("id").GetString();
        var filtered = await GetPageAsync($"/api/v1/villages/search?q=test&subdistrictId={mandalOne}");
        Assert.Equal(2, filtered.Items.Count);

        // A district from another branch contradicts the mandal.
        var otherDistrict = all.Items.First(v => v.GetProperty("officialCode").GetString() == "700004")
            .GetProperty("district").GetProperty("id").GetString();
        var problem = await GetProblemAsync(
            $"/api/v1/villages/search?q=test&districtId={otherDistrict}&subdistrictId={mandalOne}", HttpStatusCode.BadRequest);
        Assert.Equal("invalid_query", problem.GetProperty("code").GetString());
        Assert.True(problem.GetProperty("errors").TryGetProperty("subdistrictId", out _));

        var wildcard = await GetPageAsync("/api/v1/villages/search?q=" + Uri.EscapeDataString("t%"));
        Assert.Empty(wildcard.Items);
    }

    [Theory]
    [InlineData("/api/v1/villages/search?q=", "q", "required")]
    [InlineData("/api/v1/villages/search?q=%20%20t%20", "q", "too_short")]
    [InlineData("/api/v1/geography/states?limit=0", "limit", "out_of_range")]
    [InlineData("/api/v1/geography/states?limit=51", "limit", "out_of_range")]
    public async Task Invalid_queries_are_problems_with_field_errors_and_are_not_cached(string path, string field, string error)
    {
        using var response = await Client.GetAsync(path, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal("invalid_query", body.RootElement.GetProperty("code").GetString());
        Assert.Equal(error, body.RootElement.GetProperty("errors").GetProperty(field)[0].GetString());
    }

    [Fact]
    public async Task Cursor_paging_returns_each_item_once_and_rejects_changed_or_forged_cursors()
    {
        var first = await GetPageAsync("/api/v1/villages/search?q=test&limit=2");
        Assert.True(first.HasMore);
        var seen = Codes(first.Items).ToList();
        var cursor = first.NextCursor!;
        var next = first;
        while (next.HasMore)
        {
            next = await GetPageAsync("/api/v1/villages/search?q=test&limit=2&cursor=" + Uri.EscapeDataString(next.NextCursor!));
            seen.AddRange(Codes(next.Items));
        }

        Assert.Equal(5, seen.Count);
        Assert.Equal(5, seen.Distinct().Count());

        var escaped = Uri.EscapeDataString(cursor);
        var mac = cursor.IndexOf('.', StringComparison.Ordinal) + 1;
        var forged = Uri.EscapeDataString(cursor[..mac] + (cursor[mac] == 'A' ? 'B' : 'A') + cursor[(mac + 1)..]);
        foreach (var path in new[]
        {
            "/api/v1/villages/search?q=test&limit=2&cursor=" + forged,
            "/api/v1/villages/search?q=testp&limit=2&cursor=" + escaped, // different filters
            "/api/v1/geography/states?cursor=" + escaped, // different endpoint
            "/api/v1/geography/states?cursor=not-a-cursor",
        })
        {
            var problem = await GetProblemAsync(path, HttpStatusCode.BadRequest);
            Assert.Equal("invalid_cursor", problem.GetProperty("code").GetString());
        }

        var otherLanguage = await GetProblemAsync(
            "/api/v1/villages/search?q=test&limit=2&cursor=" + escaped, HttpStatusCode.BadRequest, "te");
        Assert.Equal("invalid_cursor", otherLanguage.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Unknown_ids_are_not_found_and_successes_are_publicly_cacheable_per_language()
    {
        foreach (var path in new[]
        {
            $"/api/v1/villages/{Guid.NewGuid()}",
            $"/api/v1/villages/{Guid.NewGuid()}/gram-panchayats",
            $"/api/v1/geography/states/{Guid.NewGuid()}/districts",
            $"/api/v1/geography/districts/{Guid.NewGuid()}/subdistricts",
            $"/api/v1/geography/subdistricts/{Guid.NewGuid()}/villages",
        })
        {
            using var missing = await Client.GetAsync(path, Ct);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            Assert.True(missing.Headers.CacheControl?.NoStore);
        }

        using var ok = await Client.GetAsync("/api/v1/geography/states", Ct);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.True(ok.Headers.CacheControl?.Public);
        Assert.Equal(TimeSpan.FromMinutes(5), ok.Headers.CacheControl?.MaxAge);
        Assert.Contains("Accept-Language", ok.Headers.Vary);
        Assert.Contains("en", ok.Content.Headers.ContentLanguage);
    }

    [Fact]
    public async Task Villages_omitted_by_a_later_import_disappear_and_old_cursors_stop_working()
    {
        if (_postgres is null)
        {
            Assert.Skip(TestPostgres.SkipReason);
        }

        using var reduced = new SyntheticLgd();
        reduced.Villages.RemoveAll(v => v[5] == "700005");
        reduced.Mapping.RemoveAll(m => m.Village == "700005");
        var cs = await PromotedDatabaseAsync(_postgres);
        await using var factory = Factory(cs);
        using var client = factory.CreateClient();

        var before = await GetPageAsync(client, "/api/v1/villages/search?q=test&limit=2");
        var gone = (await GetPageAsync(client, "/api/v1/villages/search?q=700005")).Items.Single();

        await PromoteAsync(cs, reduced, expectedBase: await HeadAsync(cs));

        Assert.Empty((await GetPageAsync(client, "/api/v1/villages/search?q=700005")).Items);
        using var detail = await client.GetAsync($"/api/v1/villages/{Id(gone)}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
        var problem = await GetProblemAsync(
            client, "/api/v1/villages/search?q=test&limit=2&cursor=" + Uri.EscapeDataString(before.NextCursor!), HttpStatusCode.BadRequest);
        Assert.Equal("invalid_cursor", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Search_is_rate_limited_per_client_with_retry_after()
    {
        if (_postgres is null)
        {
            Assert.Skip(TestPostgres.SkipReason);
        }

        // Its own host, so this test's budget is not shared with the other tests.
        await using var factory = Factory(await PromotedDatabaseAsync(_postgres));
        using var client = factory.CreateClient();
        for (var i = 0; i < Villora.Api.Hosting.RateLimitingSetup.GeographySearchPerMinute; i++)
        {
            using var allowed = await client.GetAsync("/api/v1/villages/search?q=test", Ct);
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        using var limited = await client.GetAsync("/api/v1/villages/search?q=test", Ct);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.NotNull(limited.Headers.RetryAfter);
        using var body = JsonDocument.Parse(await limited.Content.ReadAsStringAsync(Ct));
        Assert.Equal("rate_limited", body.RootElement.GetProperty("code").GetString());

        using var browse = await client.GetAsync("/api/v1/geography/states", Ct);
        Assert.Equal(HttpStatusCode.OK, browse.StatusCode);
    }

    [Fact]
    public async Task Only_the_configured_mandals_and_their_path_are_published()
    {
        if (_postgres is null)
        {
            Assert.Skip(TestPostgres.SkipReason);
        }

        // Publish mandal 8001 only. Both array slots are set so appsettings.json's own codes cannot leak in.
        await using var factory = Factory(await PromotedDatabaseAsync(_postgres), new Dictionary<string, string?>
        {
            ["Geography:Publication:All"] = "false",
            ["Geography:Publication:SubdistrictCodes:0"] = "8001",
            ["Geography:Publication:SubdistrictCodes:1"] = "8001",
        });
        using var client = factory.CreateClient();

        var state = Assert.Single((await GetPageAsync(client, "/api/v1/geography/states")).Items);
        var district = Assert.Single((await GetPageAsync(client, $"/api/v1/geography/states/{Id(state)}/districts")).Items);
        Assert.Equal("9001", district.GetProperty("officialCode").GetString());
        var mandals = await GetPageAsync(client, $"/api/v1/geography/districts/{Id(district)}/subdistricts");
        Assert.Equal(["8001"], Codes(mandals.Items));

        var found = await GetPageAsync(client, "/api/v1/villages/search?q=test");
        Assert.Equal(new HashSet<string> { "700001", "700002" }, Codes(found.Items).ToHashSet());

        // Everything else behaves as if it did not exist, even when its ID is known.
        var hidden = (await GetPageAsync("/api/v1/villages/search?q=700004")).Items.Single();
        var hiddenMandal = hidden.GetProperty("subdistrict").GetProperty("id").GetString();
        var hiddenDistrict = hidden.GetProperty("district").GetProperty("id").GetString();
        foreach (var path in new[]
        {
            $"/api/v1/villages/{Id(hidden)}",
            $"/api/v1/villages/{Id(hidden)}/gram-panchayats",
            $"/api/v1/geography/subdistricts/{hiddenMandal}/villages",
            $"/api/v1/geography/districts/{hiddenDistrict}/subdistricts",
        })
        {
            using var response = await client.GetAsync(path, Ct);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        var problem = await GetProblemAsync(
            client, $"/api/v1/villages/search?q=test&subdistrictId={hiddenMandal}", HttpStatusCode.BadRequest);
        Assert.True(problem.GetProperty("errors").TryGetProperty("subdistrictId", out _));
        Assert.Contains("lgdirectory.gov.in", state.GetProperty("reference").GetProperty("attribution").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Openapi_describes_every_geography_operation()
    {
        await using var factory = Factory(string.Empty);
        using var client = factory.CreateClient();

        using var doc = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json", Ct));

        var paths = doc.RootElement.GetProperty("paths");
        foreach (var path in new[]
        {
            "/api/v1/geography/states",
            "/api/v1/geography/states/{stateId}/districts",
            "/api/v1/geography/districts/{districtId}/subdistricts",
            "/api/v1/geography/subdistricts/{subdistrictId}/villages",
            "/api/v1/villages/search",
            "/api/v1/villages/{villageId}",
            "/api/v1/villages/{villageId}/gram-panchayats",
        })
        {
            Assert.True(paths.TryGetProperty(path, out _), path);
        }
    }

    // --- helpers -------------------------------------------------------------------------------------------------

    private sealed record PageBody(List<JsonElement> Items, bool HasMore, string? NextCursor);

    private static WebApplicationFactory<Program> Factory(
        string connectionString, IReadOnlyDictionary<string, string?>? settings = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
            {
                // Publish the whole synthetic reference unless a test narrows it.
                var values = new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Villora"] = connectionString,
                    ["Geography:Publication:All"] = "true",
                };
                foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
                {
                    values[key] = value;
                }

                config.AddInMemoryCollection(values);
            }));

    private static async Task<string> PromotedDatabaseAsync(TestPostgres postgres)
    {
        var cs = await postgres.CreateDatabaseAsync(Ct);
        await using (var db = Context(cs))
        {
            await db.Database.MigrateAsync(Ct);
        }

        using var fixture = new SyntheticLgd();
        await PromoteAsync(cs, fixture, expectedBase: null);
        return cs;
    }

    private static VilloraDbContext Context(string cs) =>
        new(new DbContextOptionsBuilder<VilloraDbContext>()
            .UseNpgsql(cs, o => o.MigrationsAssembly(typeof(VilloraDbContext).Assembly.GetName().Name)).Options);

    private static async Task PromoteAsync(string cs, SyntheticLgd fixture, Guid? expectedBase)
    {
        var snapshot = LgdSnapshotBuilder.Build(fixture.Write(), SyntheticLgd.StateCode);
        await using var db = Context(cs);
        var result = await ReferencePromoter.PromoteAsync(
            db, snapshot, new PromotionRequest(expectedBase, snapshot.Fingerprint, "test-operator", "endpoint test", "corr-test"),
            TimeProvider.System, dryRun: false, Ct);
        Assert.Equal("promoted", result.Outcome);
    }

    private static async Task<Guid> HeadAsync(string cs)
    {
        await using var db = Context(cs);
        return await db.Set<Villora.Modules.Geography.Domain.ReferenceHead>().Select(h => h.RevisionId).SingleAsync(Ct);
    }

    private async Task<JsonElement> VillageByCodeAsync(string code) =>
        (await GetPageAsync("/api/v1/villages/search?q=" + code)).Items.Single();

    private Task<PageBody> GetPageAsync(string path, string? language = null) => GetPageAsync(Client, path, language);

    private static async Task<PageBody> GetPageAsync(HttpClient client, string path, string? language = null)
    {
        var root = await GetJsonAsync(client, path, language);
        var page = root.GetProperty("page");
        return new PageBody(
            root.GetProperty("items").EnumerateArray().ToList(),
            page.GetProperty("hasMore").GetBoolean(),
            page.GetProperty("nextCursor").GetString());
    }

    private Task<JsonElement> GetJsonAsync(string path) => GetJsonAsync(Client, path, null);

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, string path, string? language)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (language is not null)
        {
            request.Headers.TryAddWithoutValidation("Accept-Language", language);
        }

        using var response = await client.SendAsync(request, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return doc.RootElement.Clone();
    }

    private Task<JsonElement> GetProblemAsync(string path, HttpStatusCode status, string? language = null) =>
        GetProblemAsync(Client, path, status, language);

    private static async Task<JsonElement> GetProblemAsync(HttpClient client, string path, HttpStatusCode status, string? language = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (language is not null)
        {
            request.Headers.TryAddWithoutValidation("Accept-Language", language);
        }

        using var response = await client.SendAsync(request, Ct);
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return doc.RootElement.Clone();
    }

    private static string Id(JsonElement item) => item.GetProperty("id").GetString()!;

    private static string[] Codes(IEnumerable<JsonElement> items) =>
        items.Select(i => i.GetProperty("officialCode").GetString()!).ToArray();
}
