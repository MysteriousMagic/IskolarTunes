using System.Text.RegularExpressions;
using IskolarTunes.Models;

namespace IskolarTunes.Services;

public static class SocialLinkRules
{
    public const int MaxLinks = 10;
    public const int MaxOtherLinks = 3;
    public const int MaxValueLength = 300;

    private static readonly Dictionary<SocialPlatform, string[]> Hosts = new()
    {
        [SocialPlatform.X] = new[] { "x.com", "twitter.com" },
        [SocialPlatform.Instagram] = new[] { "instagram.com" },
        [SocialPlatform.Facebook] = new[] { "facebook.com", "fb.com", "fb.me" },
        [SocialPlatform.TikTok] = new[] { "tiktok.com" },
        [SocialPlatform.YouTube] = new[] { "youtube.com", "youtu.be" },
        [SocialPlatform.Twitch] = new[] { "twitch.tv" },
        [SocialPlatform.Reddit] = new[] { "reddit.com" },
        [SocialPlatform.Spotify] = new[] { "spotify.com" },
        [SocialPlatform.SoundCloud] = new[] { "soundcloud.com" },
        [SocialPlatform.Bandcamp] = new[] { "bandcamp.com" },
        [SocialPlatform.AppleMusic] = new[] { "music.apple.com", "itunes.apple.com" },
        [SocialPlatform.GitHub] = new[] { "github.com" },
        [SocialPlatform.LinkedIn] = new[] { "linkedin.com" },
        [SocialPlatform.Threads] = new[] { "threads.net", "threads.com" },
        [SocialPlatform.Bluesky] = new[] { "bsky.app" },
        [SocialPlatform.Snapchat] = new[] { "snapchat.com" },
        [SocialPlatform.Pinterest] = new[] { "pinterest.com", "pin.it" },
    };

    private static readonly Regex DiscordHandle = new("^[a-z0-9_.]{2,32}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex TelegramHandle = new("^[A-Za-z0-9_]{5,32}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string DisplayName(SocialPlatform p) => p switch
    {
        SocialPlatform.X => "X (Twitter)",
        SocialPlatform.AppleMusic => "Apple Music",
        _ => p.ToString()
    };

    public static string Placeholder(SocialPlatform p) => p switch
    {
        SocialPlatform.Discord => "username (letters, numbers, _ and .)",
        SocialPlatform.Telegram => "username (5 to 32 characters)",
        SocialPlatform.Other or SocialPlatform.Website => "https://example.com/you",
        _ => "https://" + Hosts[p][0] + "/..."
    };

    // The link to render for other users. Discord has no public profile URL, so it is shown as text.
    public static string? ToHref(SocialPlatform p, string value) => p switch
    {
        SocialPlatform.Discord => null,
        SocialPlatform.Telegram => "https://t.me/" + value,
        _ => value
    };

    public static bool TryNormalize(
        SocialPlatform platform,
        string? raw,
        out string normalized,
        out string error,
        bool allowHttp = false)
    {
        normalized = string.Empty;
        error = string.Empty;

        var input = (raw ?? string.Empty).Trim();
        if (input.Length == 0) { error = "Enter a value."; return false; }
        if (input.Length > MaxValueLength) { error = $"Use at most {MaxValueLength} characters."; return false; }
        if (input.Any(char.IsControl)) { error = "Remove special control characters."; return false; }

        if (platform == SocialPlatform.Discord)
        {
            var h = input.TrimStart('@').ToLowerInvariant();
            if (!DiscordHandle.IsMatch(h) || h.Contains(".."))
            {
                error = "Discord usernames use 2 to 32 letters, numbers, underscores or periods.";
                return false;
            }
            normalized = h;
            return true;
        }

        if (platform == SocialPlatform.Telegram)
        {
            var h = input;
            if (h.StartsWith("https://t.me/", StringComparison.OrdinalIgnoreCase))
                h = h["https://t.me/".Length..].TrimEnd('/');
            h = h.TrimStart('@');
            if (!TelegramHandle.IsMatch(h))
            {
                error = "Telegram usernames use 5 to 32 letters, numbers or underscores.";
                return false;
            }
            normalized = h;
            return true;
        }

        var text = input.Contains("://") ? input : "https://" + input;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)) { error = "Enter a valid link."; return false; }
        if (uri.Scheme != Uri.UriSchemeHttps && !(allowHttp && uri.Scheme == Uri.UriSchemeHttp))
        {
            error = allowHttp ? "Links must start with http:// or https://" : "Links must start with https://";
            return false;
        }
        if (!string.IsNullOrEmpty(uri.UserInfo)) { error = "Remove the username and password from the link."; return false; }
        if (uri.HostNameType != UriHostNameType.Dns || !uri.Host.Contains('.'))
        {
            error = "Enter a link to a public website.";
            return false;
        }

        if (Hosts.TryGetValue(platform, out var allowed))
        {
            var host = uri.Host.ToLowerInvariant();
            if (!allowed.Any(a => host == a || host.EndsWith("." + a)))
            {
                error = $"This must be a {DisplayName(platform)} link (for example {allowed[0]}).";
                return false;
            }
        }

        normalized = uri.AbsoluteUri;
        if (normalized.Length > MaxValueLength)
        {
            error = $"Use at most {MaxValueLength} characters.";
            return false;
        }
        return true;
    }
}