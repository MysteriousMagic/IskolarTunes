using System.Net;
using System.Security.Claims;
using IskolarTunes.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace IskolarTunes.Services;

public class LoginAlertService
{
    private const string CookieName = "it-known";
    private const int MaxRemembered = 20;

    private readonly UserManager<ApplicationUser> _users;
    private readonly UserSettingsService _settings;
    private readonly IEmailSender _email;
    private readonly IDataProtector _protector;
    private readonly ILogger<LoginAlertService> _logger;

    public LoginAlertService(
        UserManager<ApplicationUser> users,
        UserSettingsService settings,
        IEmailSender email,
        IDataProtectionProvider protection,
        ILogger<LoginAlertService> logger)
    {
        _users = users;
        _settings = settings;
        _email = email;
        _protector = protection.CreateProtector("IskolarTunes.KnownBrowsers");
        _logger = logger;
    }

    public async Task HandleSignInAsync(HttpContext http, ClaimsPrincipal principal)
    {
        try
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return;

            var known = ReadKnown(http);
            if (known.Contains(userId)) return;

            // Remember this browser for this account, whatever happens next.
            known.Insert(0, userId);
            WriteKnown(http, known.Take(MaxRemembered));

            var user = await _users.FindByIdAsync(userId);
            if (user == null || string.IsNullOrEmpty(user.Email)) return;

            // A brand-new account signing in for the first time is not suspicious.
            if (user.CreatedAt > DateTime.UtcNow.AddMinutes(-10)) return;

            var prefs = await _settings.GetAllAsync(userId);
            if (prefs["alertlogin"] != "1") return;

            var when = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8));
            var ip = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var agent = http.Request.Headers.UserAgent.ToString();
            if (agent.Length > 150) agent = agent[..150];
            var url = $"{http.Request.Scheme}://{http.Request.Host}/settings#security";

            var body =
                "<p>Your IskolarTunes account was just signed in from a new browser.</p>" +
                "<ul>" +
                $"<li>Time: {WebUtility.HtmlEncode(when.ToString("MMMM d, yyyy h:mm tt"))} (Philippine time)</li>" +
                $"<li>IP address: {WebUtility.HtmlEncode(ip)}</li>" +
                $"<li>Browser: {WebUtility.HtmlEncode(agent)}</li>" +
                "</ul>" +
                "<p>If this was you, you can ignore this email.</p>" +
                $"<p>If it was not you, <a href='{WebUtility.HtmlEncode(url)}'>open Security settings</a>, change your password and choose Sign out everywhere.</p>";

            var email = user.Email;
            var sender = _email;
            var logger = _logger;

            // Do not make the person wait for the email server.
            _ = Task.Run(async () =>
            {
                try { await sender.SendEmailAsync(email, "New sign-in to IskolarTunes", body); }
                catch (Exception ex) { logger.LogError(ex, "Could not send the login alert"); }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login alert check failed");
        }
    }

    private List<string> ReadKnown(HttpContext http)
    {
        if (!http.Request.Cookies.TryGetValue(CookieName, out var raw) || string.IsNullOrEmpty(raw))
            return new List<string>();
        try
        {
            return _protector.Unprotect(raw)
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .ToList();
        }
        catch
        {
            return new List<string>();
        }
    }

    private void WriteKnown(HttpContext http, IEnumerable<string> ids)
    {
        http.Response.Cookies.Append(CookieName, _protector.Protect(string.Join(',', ids)), new CookieOptions
        {
            HttpOnly = true,
            Secure = http.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            Expires = DateTimeOffset.UtcNow.AddYears(1)
        });
    }
}