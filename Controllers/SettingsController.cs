using System.Security.Claims;
using System.Text.Json;
using IskolarTunes.Models;
using IskolarTunes.Services;
using IskolarTunes.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskolarTunes.Controllers;

[Authorize]
[Route("settings")]
public class SettingsController : Controller
{
    private static readonly string[] ClientKeys =
    {
        "theme", "txt", "dens", "rmot", "hic", "focus", "spin", "lang",
        "autoplay", "rep", "xfade", "gapless", "norm", "eq", "mono", "showpnl", "keyson", "announce"
    };

    private readonly UserSettingsService _settings;
    private readonly ProfileService _profile;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public SettingsController(
        UserSettingsService settings,
        ProfileService profile,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _settings = settings;
        _profile = profile;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private IActionResult Fail(params FieldError[] errors) =>
        BadRequest(new { ok = false, errors = errors.Select(e => new { field = e.Field, message = e.Message }) });

    // ---- Page ----
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return NotFound();

        var logins = await _userManager.GetLoginsAsync(user);
        var vm = new SettingsViewModel
        {
            Values = await _settings.GetAllAsync(UserId),
            Profile = await _profile.LoadAsync(UserId),
            Security = new SecurityInfo
            {
                Email = user.Email ?? string.Empty,
                HasPassword = await _userManager.HasPasswordAsync(user),
                TwoFactorEnabled = await _userManager.GetTwoFactorEnabledAsync(user),
                RecoveryCodesLeft = await _userManager.CountRecoveryCodesAsync(user),
                Providers = logins.Select(l => l.ProviderDisplayName ?? l.LoginProvider).ToList()
            }
        };
        return View(vm);
    }

    // ---- Preferences ----
    [HttpGet("prefs")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Prefs()
    {
        var all = await _settings.GetAllAsync(UserId);
        return Json(ClientKeys.ToDictionary(k => k, k => all[k]));
    }

    [HttpPost("save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(string? key, string? value)
    {
        if (string.IsNullOrEmpty(key) || value == null) return BadRequest();
        var ok = await _settings.SetAsync(UserId, key, value);
        return ok ? Ok() : BadRequest();
    }

    [HttpPost("reset")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reset()
    {
        await _settings.ResetAsync(UserId);
        return RedirectToAction("Index", "Settings", new { }, "advanced");
    }

    // ---- Profile ----
    [HttpPost("profile")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfile([FromBody] ProfileInput? input)
    {
        if (input == null) return Fail(new FieldError("", "Invalid request."));

        var errors = new List<FieldError>();
        foreach (var entry in ModelState.Where(e => e.Value != null && e.Value.Errors.Count > 0))
            errors.Add(new FieldError(entry.Key, entry.Value!.Errors[0].ErrorMessage));

        if (errors.Count == 0)
            errors = await _profile.SaveAsync(UserId, input);

        if (errors.Count > 0) return Fail(errors.ToArray());

        var user = await _userManager.GetUserAsync(User);
        if (user != null) await _signInManager.RefreshSignInAsync(user);

        return Ok(new { ok = true });
    }

    // ---- Security ----
    [HttpPost("password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword([FromBody] PasswordInput? input)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null || input == null) return Fail(new FieldError("Password", "Invalid request."));

        var hasPassword = await _userManager.HasPasswordAsync(user);
        var errors = new List<FieldError>();

        if (hasPassword && string.IsNullOrEmpty(input.CurrentPassword))
            errors.Add(new FieldError("CurrentPassword", "Enter your current password."));
        if (string.IsNullOrEmpty(input.NewPassword))
            errors.Add(new FieldError("NewPassword", "Enter a new password."));
        else if (input.NewPassword != input.ConfirmPassword)
            errors.Add(new FieldError("ConfirmPassword", "The passwords do not match."));

        if (errors.Count > 0) return Fail(errors.ToArray());

        var result = hasPassword
            ? await _userManager.ChangePasswordAsync(user, input.CurrentPassword!, input.NewPassword!)
            : await _userManager.AddPasswordAsync(user, input.NewPassword!);

        if (!result.Succeeded)
        {
            return Fail(result.Errors
                .Select(e => new FieldError(
                    e.Code == nameof(IdentityErrorDescriber.PasswordMismatch) ? "CurrentPassword" : "NewPassword",
                    e.Description))
                .ToArray());
        }

        await _signInManager.RefreshSignInAsync(user);
        return Ok(new { ok = true });
    }

    [HttpPost("signout-everywhere")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SignOutEverywhere()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user != null) await _userManager.UpdateSecurityStampAsync(user);
        await _signInManager.SignOutAsync();
        return RedirectToPage("/Account/Login", new { area = "Identity" });
    }

    // ---- Data ----
    [HttpGet("export")]
    public async Task<IActionResult> Export()
    {
        var data = await _profile.ExportAsync(UserId);
        if (data == null) return NotFound();

        var json = JsonSerializer.SerializeToUtf8Bytes(data, new JsonSerializerOptions { WriteIndented = true });
        return File(json, "application/json", "iskolartunes-data.json");
    }

    [HttpPost("delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAccount([FromBody] DeleteInput? input)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null || input == null) return Fail(new FieldError("Delete", "Invalid request."));

        var typed = input.Confirm ?? string.Empty;
        var hasPassword = await _userManager.HasPasswordAsync(user);
        var confirmed = hasPassword
            ? await _userManager.CheckPasswordAsync(user, typed)
            : string.Equals(typed.Trim(), user.Email, StringComparison.OrdinalIgnoreCase);

        if (!confirmed)
        {
            return Fail(new FieldError("Delete",
                hasPassword ? "That password is not correct." : "Type your email address exactly."));
        }

        try
        {
            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
                return Fail(new FieldError("Delete", "We could not delete your account. Please try again."));
        }
        catch (DbUpdateException)
        {
            return Fail(new FieldError("Delete", "Your account still has linked data that blocks deletion."));
        }

        await _signInManager.SignOutAsync();
        return Ok(new { ok = true, redirect = Url.Action("Index", "Home") });
    }
}