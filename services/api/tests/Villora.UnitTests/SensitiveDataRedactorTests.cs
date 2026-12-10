using Villora.Api.Logging;

namespace Villora.UnitTests;

public class SensitiveDataRedactorTests
{
    [Theory]
    [InlineData("phoneNumber")]
    [InlineData("OtpCode")]
    [InlineData("accessToken")]
    [InlineData("Authorization")]
    [InlineData("pushToken")]
    [InlineData("SignedUrl")]
    [InlineData("ConnectionString")]
    [InlineData("homeAddress")]
    [InlineData("verificationEvidenceKey")]
    public void Sensitive_keys_are_redacted_regardless_of_value(string key)
    {
        Assert.Equal(SensitiveDataRedactor.Redacted, SensitiveDataRedactor.RedactValue(key, "anything"));
    }

    [Fact]
    public void Ordinary_keys_keep_their_values()
    {
        Assert.Equal("Home", SensitiveDataRedactor.RedactValue("Route", "Home"));
    }

    [Theory]
    [InlineData("call +91 98765 43210 now", "+91 98765 43210")]
    [InlineData("call 9876543210 now", "9876543210")]
    [InlineData("call 98765-43210 now", "98765-43210")]
    public void Phone_numbers_are_removed_from_text(string input, string secret)
    {
        var redacted = SensitiveDataRedactor.RedactText(input);
        Assert.DoesNotContain(secret, redacted);
        Assert.Contains("[REDACTED_PHONE]", redacted);
    }

    [Fact]
    public void Bearer_tokens_and_jwts_are_removed()
    {
        const string jwt = "eyJhbGciOiJSUzI1NiJ9.eyJzdWIiOiIxMjM0NTYifQ.c2lnbmF0dXJl";
        var redacted = SensitiveDataRedactor.RedactText($"header Bearer abc.def-ghi and body {jwt}");
        Assert.DoesNotContain("abc.def-ghi", redacted);
        Assert.DoesNotContain(jwt, redacted);
    }

    [Fact]
    public void Signed_url_query_strings_are_removed()
    {
        var redacted = SensitiveDataRedactor.RedactText("upload https://storage.example.invalid/q/abc?X-Amz-Signature=deadbeef&X-Amz-Expires=60 done");
        Assert.DoesNotContain("deadbeef", redacted);
        Assert.Contains("https://storage.example.invalid/q/abc?[REDACTED_QUERY]", redacted);
    }

    [Fact]
    public void Ipv4_addresses_lose_their_last_octet()
    {
        Assert.Equal("client 203.0.113.0", SensitiveDataRedactor.RedactText("client 203.0.113.77"));
    }

    [Fact]
    public void Ordinary_text_and_dates_are_unchanged()
    {
        const string text = "Published 2026-11-13 10:00:00 for village 42";
        Assert.Equal(text, SensitiveDataRedactor.RedactText(text));
    }
}
