using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Villora.Api.Geography;
using Villora.Api.Hosting;
using Villora.Modules.Geography.Reading;

namespace Villora.UnitTests.Geography;

public class DisplayNamesTests
{
    [Fact]
    public void English_always_uses_the_official_name_without_fallback()
    {
        var name = DisplayNames.Choose("Testpadu", "టెస్ట్పాడు", "telugu", "en");

        Assert.Equal(new DisplayName("Testpadu", "en", UsedFallback: false), name);
    }

    [Fact]
    public void Telugu_uses_a_telugu_script_local_name()
    {
        var name = DisplayNames.Choose("Testpadu", "టెస్ట్\u200Cపాడు", "telugu", "te");

        Assert.Equal(new DisplayName("టెస్ట్\u200Cపాడు", "te", UsedFallback: false), name);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("TEST DISTRICT B", "latin")]
    [InlineData("Test టెస్ట్", "latin+telugu")]
    [InlineData("12", "no-letters")]
    public void Telugu_falls_back_to_the_marked_official_name_when_no_telugu_name_exists(string? local, string? script)
    {
        var name = DisplayNames.Choose("Test District B", local, script, "te");

        Assert.Equal(new DisplayName("Test District B", "en", UsedFallback: true), name);
    }

    [Fact]
    public void Andhra_pradesh_sub_districts_are_mandals_and_other_states_use_the_generic_term()
    {
        Assert.Equal("mandal", SubdistrictTerms.ForState("28"));
        Assert.Equal("subdistrict", SubdistrictTerms.ForState("99"));
    }
}

public class SearchTextTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("   ", "")]
    [InlineData("  Test   padu \t ", "Test padu")]
    public void Normalize_trims_and_collapses_whitespace(string? input, string expected) =>
        Assert.Equal(expected, SearchText.Normalize(input));

    [Fact]
    public void Normalize_composes_unicode_so_equivalent_input_matches_stored_names()
    {
        var decomposed = "Cafe\u0301";

        Assert.Equal("Caf\u00e9", SearchText.Normalize(decomposed));
    }

    [Fact]
    public void Normalize_removes_zero_width_joiners()
    {
        Assert.Equal("టెస్ట్పా", SearchText.Normalize("టెస్ట్\u200Cపా\u200D"));
    }

    [Fact]
    public void Length_counts_user_perceived_characters()
    {
        // "కి" is a consonant plus a vowel sign: two UTF-16 units, one character to the reader.
        Assert.Equal(1, SearchText.Length("కి"));
        Assert.Equal(2, SearchText.Length("ab"));
    }

    [Theory]
    [InlineData("Test", "%test%")]
    [InlineData("50%_off", @"%50\%\_off%")]
    [InlineData(@"a\b", @"%a\\b%")]
    public void Contains_pattern_lowercases_and_escapes_like_metacharacters(string input, string expected) =>
        Assert.Equal(expected, SearchText.ContainsPattern(input));
}

public class RequestLanguageTests
{
    [Theory]
    [InlineData(null, "en")]
    [InlineData("te-IN,te;q=0.9,en;q=0.5", "te")]
    [InlineData("fr-FR, te;q=0.8, en;q=0.9", "en")]
    [InlineData("fr, de", "en")]
    [InlineData("te;q=0, en", "en")]
    [InlineData("TE", "te")]
    [InlineData("*", "en")]
    public void Resolves_the_preferred_supported_language(string? header, string expected)
    {
        var http = new DefaultHttpContext();
        if (header is not null)
        {
            http.Request.Headers.AcceptLanguage = header;
        }

        Assert.Equal(expected, RequestLanguage.Resolve(http.Request));
    }
}

public class PageCursorsTests
{
    private sealed class ManualClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static readonly Keyset Position = new("Testpadu", Guid.Parse("01a26dd7-5b91-7ba4-a9e3-b65b037365c3"));

    [Fact]
    public void A_cursor_round_trips_for_the_same_binding()
    {
        var cursors = new PageCursors(new ManualClock(DateTimeOffset.UnixEpoch));

        var token = cursors.Create("villages:abc\nen\nIN-28=1", Position);

        Assert.Equal(Position, cursors.TryRead(token, "villages:abc\nen\nIN-28=1"));
    }

    [Fact]
    public void A_cursor_is_rejected_for_another_binding_after_expiry_or_when_altered()
    {
        var clock = new ManualClock(DateTimeOffset.UnixEpoch);
        var cursors = new PageCursors(clock);
        var token = cursors.Create("a", Position);

        Assert.Null(cursors.TryRead(token, "b"));
        Assert.Null(cursors.TryRead(AlterMac(token), "a"));
        Assert.Null(cursors.TryRead("x" + token, "a"));
        Assert.Null(cursors.TryRead("", "a"));
        Assert.Null(cursors.TryRead("no-dot", "a"));
        Assert.Null(cursors.TryRead(new string('a', 2000) + ".b", "a"));

        clock.Now += PageCursors.Lifetime + TimeSpan.FromSeconds(1);
        Assert.Null(cursors.TryRead(token, "a"));
    }

    // Changes the first MAC character. The last character of a base64url-encoded 32-byte MAC has two unused bits,
    // so altering only that character can decode to the same MAC.
    internal static string AlterMac(string token)
    {
        var i = token.IndexOf('.', StringComparison.Ordinal) + 1;
        return token[..i] + (token[i] == 'A' ? 'B' : 'A') + token[(i + 1)..];
    }

    [Fact]
    public void Cursors_from_another_process_key_are_rejected()
    {
        var clock = new ManualClock(DateTimeOffset.UnixEpoch);
        var token = new PageCursors(clock).Create("a", Position);

        Assert.Null(new PageCursors(clock).TryRead(token, "a"));
    }
}

public class GeographyPublicationTests
{
    private static IConfiguration Config(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value)))
            .Build();

    [Fact]
    public void Nothing_is_published_unless_configured()
    {
        var scope = GeographyPublication.Read(Config());

        Assert.False(scope.IsEverything);
        Assert.Empty(scope.SubdistrictCodes);
    }

    [Fact]
    public void Configured_codes_are_published_once_each()
    {
        var scope = GeographyPublication.Read(Config(
            ("Geography:Publication:SubdistrictCodes:0", "5400"),
            ("Geography:Publication:SubdistrictCodes:1", "5406"),
            ("Geography:Publication:SubdistrictCodes:2", "5400")));

        Assert.Equal(["5400", "5406"], scope.SubdistrictCodes);
    }

    [Fact]
    public void All_publishes_everything()
    {
        Assert.True(GeographyPublication.Read(Config(("Geography:Publication:All", "true"))).IsEverything);
    }

    [Theory]
    [InlineData("Nagari")]
    [InlineData("5406 ")]
    [InlineData("12345678901234567")]
    public void An_invalid_code_stops_startup(string code)
    {
        Assert.Throws<InvalidOperationException>(() =>
            GeographyPublication.Read(Config(("Geography:Publication:SubdistrictCodes:0", code))));
    }

    [Fact]
    public void The_committed_preview_scope_is_narayanavanam_and_nagari()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        var scope = GeographyPublication.Read(new ConfigurationBuilder().AddJsonFile(path).Build());

        Assert.False(scope.IsEverything);
        Assert.Equal(["5400", "5406"], scope.SubdistrictCodes);
    }
}
