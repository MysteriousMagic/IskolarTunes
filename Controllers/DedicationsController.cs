using System.Security.Claims;
using IskolarTunes.Services;
using IskolarTunes.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IskolarTunes.Controllers;

[Authorize]
[Route("dedications")]
public class DedicationsController : Controller
{
    private readonly DedicationService _dedications;
    private readonly UserSettingsService _settings;

    public DedicationsController(DedicationService dedications, UserSettingsService settings)
    {
        _dedications = dedications;
        _settings = settings;
    }

    [HttpGet("wall")]
    public async Task<IActionResult> Wall()
    {
        var notes = await _dedications.GetWallAsync();
        return PartialView("_Wall", notes);
    }

    [HttpGet("compose")]
    public async Task<IActionResult> Compose()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var prefs = await _settings.GetAllAsync(userId);

        var vm = new DedicationComposeViewModel
        {
            Tracks = (await _dedications.GetComposeOptionsAsync()).ToList(),
            AnonymousByDefault = prefs["anon"] == "1"
        };
        return PartialView("_Composer", vm);
    }

    [HttpGet("details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var vm = await _dedications.GetDetailsAsync(id);
        if (vm == null) return NotFound();
        return PartialView("_Reader", vm);
    }

    [HttpPost("create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string? toName, int trackId, string? message, string? fromName, bool sendAnonymously)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Challenge();

        var result = await _dedications.CreateAsync(userId, toName, trackId, message, fromName, sendAnonymously);
        return StatusCode(result.StatusCode, new
        {
            ok = result.Ok,
            message = result.Message,
            data = result.Id.HasValue ? new { id = result.Id.Value } : null
        });
    }

    [HttpPost("report"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Report(int id, string? reason)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Challenge();

        var result = await _dedications.ReportAsync(id, userId, reason);
        return StatusCode(result.StatusCode, new
        {
            ok = result.Ok,
            message = result.Message,
            data = (object?)null
        });
    }
}
