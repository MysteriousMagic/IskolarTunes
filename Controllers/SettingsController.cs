using System.Security.Claims;
using IskolarTunes.Models;
using IskolarTunes.Services;
using IskolarTunes.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IskolarTunes.Controllers;

[Authorize]
[Route("settings")]
public class SettingsController : Controller
{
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

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var vm = new SettingsViewModel
        {
            Values = await _settings.GetAllAsync(UserId),
            Profile = await _profile.LoadAsync(UserId)
        };
        return View(vm);
    }

    [HttpPost("save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(string? key, string? value)
    {
        if (string.IsNullOrEmpty(key) || value == null) return BadRequest();
        var ok = await _settings.SetAsync(UserId, key, value);
        return ok ? Ok() : BadRequest();
    }

    [HttpPost("profile")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfile([FromBody] ProfileInput? input)
    {
        if (input == null)
            return BadRequest(new { ok = false, errors = new[] { new { field = "", message = "Invalid request." } } });

        var errors = new List<FieldError>();
        foreach (var entry in ModelState.Where(e => e.Value != null && e.Value.Errors.Count > 0))
            errors.Add(new FieldError(entry.Key, entry.Value!.Errors[0].ErrorMessage));

        if (errors.Count == 0)
            errors = await _profile.SaveAsync(UserId, input);

        if (errors.Count > 0)
            return BadRequest(new { ok = false, errors = errors.Select(e => new { field = e.Field, message = e.Message }) });

        var user = await _userManager.GetUserAsync(User);
        if (user != null) await _signInManager.RefreshSignInAsync(user);

        return Ok(new { ok = true });
    }
}