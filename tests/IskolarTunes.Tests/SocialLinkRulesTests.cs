using IskolarTunes.Models;
using IskolarTunes.Services;

namespace IskolarTunes.Tests;

public sealed class SocialLinkRulesTests
{
    [Fact]
    public void TryNormalize_RejectsHttpByDefault()
    {
        var accepted = SocialLinkRules.TryNormalize(
            SocialPlatform.Other,
            "http://example.com/artist",
            out _,
            out var error);

        Assert.False(accepted);
        Assert.Equal("Links must start with https://", error);
    }

    [Fact]
    public void TryNormalize_AllowsHttpWhenArtistSettingsOptIn()
    {
        var accepted = SocialLinkRules.TryNormalize(
            SocialPlatform.Other,
            "http://example.com/artist",
            out var normalized,
            out var error,
            allowHttp: true);

        Assert.True(accepted);
        Assert.Empty(error);
        Assert.Equal("http://example.com/artist", normalized);
    }

    [Fact]
    public void TryNormalize_RejectsHostsThatOnlyContainThePlatformName()
    {
        var accepted = SocialLinkRules.TryNormalize(
            SocialPlatform.Instagram,
            "https://instagram.com.attacker.example/profile",
            out _,
            out var error);

        Assert.False(accepted);
        Assert.Contains("Instagram link", error);
    }

    [Fact]
    public void TryNormalize_RejectsCredentialsInPublicLink()
    {
        var accepted = SocialLinkRules.TryNormalize(
            SocialPlatform.Other,
            "https://user:password@example.com/artist",
            out _,
            out var error,
            allowHttp: true);

        Assert.False(accepted);
        Assert.Contains("username and password", error);
    }
}
