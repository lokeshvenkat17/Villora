using Villora.Api.Hosting;

namespace Villora.UnitTests;

public class CorrelationIdTests
{
    [Theory]
    [InlineData("abc-123")]
    [InlineData("0194a5c2e0b17c6f8d3b2a1f9e8d7c6b")]
    [InlineData("a.b_c-D9")]
    public void Accepts_short_header_safe_identifiers(string value) => Assert.True(CorrelationId.IsValid(value));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("has space")]
    [InlineData("line\nbreak")]
    [InlineData("<script>")]
    [InlineData("0123456789012345678901234567890123456789012345678901234567890123456789")]
    public void Rejects_empty_unsafe_or_overlong_values(string? value) => Assert.False(CorrelationId.IsValid(value));

    [Fact]
    public void Generated_ids_are_valid_and_unique()
    {
        var first = CorrelationId.Generate();
        Assert.True(CorrelationId.IsValid(first));
        Assert.NotEqual(first, CorrelationId.Generate());
    }
}
