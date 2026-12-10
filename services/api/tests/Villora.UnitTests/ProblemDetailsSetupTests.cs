using Villora.Api.Hosting;

namespace Villora.UnitTests;

public class ProblemDetailsSetupTests
{
    [Theory]
    [InlineData(400, "bad_request")]
    [InlineData(401, "unauthenticated")]
    [InlineData(403, "forbidden")]
    [InlineData(404, "not_found")]
    [InlineData(409, "conflict")]
    [InlineData(422, "validation_failed")]
    [InlineData(429, "rate_limited")]
    [InlineData(500, "internal_error")]
    [InlineData(503, "service_unavailable")]
    [InlineData(418, "http_418")]
    public void Status_codes_map_to_stable_error_codes(int status, string code) =>
        Assert.Equal(code, ProblemDetailsSetup.CodeFor(status));

    [Theory]
    [InlineData(400)]
    [InlineData(404)]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(418)]
    public void Titles_are_fixed_non_empty_text_without_exception_detail(int status)
    {
        var title = ProblemDetailsSetup.TitleFor(status);
        Assert.False(string.IsNullOrWhiteSpace(title));
        Assert.DoesNotContain("exception", title, StringComparison.OrdinalIgnoreCase);
    }
}
