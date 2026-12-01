using IskolarTunes.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IskolarTunes.Controllers;

[Authorize]
[Route("library")]
public sealed class LibraryController : Controller
{
    private readonly LibraryService _library;
    private readonly UserManager<ApplicationUser> _userManager;

    public LibraryController(LibraryService library, UserManager<ApplicationUser> userManager)
    {
        _library = library;
        _userManager = userManager;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? filter, string? sort, string? view, string? q)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();

        var model = await _library.GetItemsAsync(userId, filter, sort, view, q);
        return View(model);
    }

    [HttpPost("createplaylist")]
    public async Task<IActionResult> CreatePlaylist(string? name)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();

        var result = await _library.CreatePlaylistAsync(userId, name);
        if (result.Success)
            TempData["Success"] = result.Message;
        else
            TempData["LibraryError"] = result.Message;

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("createfolder")]
    public async Task<IActionResult> CreateFolder(string? name)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();

        var result = await _library.CreateFolderAsync(userId, name);
        if (result.Success)
            TempData["Success"] = result.Message;
        else
            TempData["LibraryError"] = result.Message;

        return RedirectToAction(nameof(Index));
    }
}
