using System.Security.Claims;
using IskolarTunes.Services;
using IskolarTunes.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IskolarTunes.Controllers;

[Authorize]
[Route("settings")]
public class SettingsController : Controller
{
    private readonly UserSettingsService _settings;

    public SettingsController(UserSettingsService settings)
    {
        _settings = settings;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var vm = new SettingsViewModel
        {
            Values = await _settings.GetAllAsync(UserId)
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
}