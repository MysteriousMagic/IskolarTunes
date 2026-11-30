using IskolarTunes.Data;
using IskolarTunes.Services;
using IskolarTunes.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IskolarTunes.Controllers;

[Authorize]
public class ArtistsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ProfileService _profiles;

    public ArtistsController(ApplicationDbContext context, ProfileService profiles)
    {
        _context = context;
        _profiles = profiles;
    }

    [HttpGet("artists/{id}")]
    public async Task<IActionResult> Details(string id)
    {
        var artist = await _context.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new { u.Id, u.FullName })
            .FirstOrDefaultAsync();

        if (artist == null) return NotFound();

        var me = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var profile = await _profiles.GetPublicAsync(id, me);

        var tracks = await _context.Tracks.AsNoTracking().PublicTracks()
            .Where(t => t.UploaderId == id)
            .OrderByDescending(t => t.UploadedAt)
            .Select(t => new ArtistTrackViewModel
            {
                Id = t.Id,
                Title = t.Title,
                Genre = t.Genre,
                HasCover = t.CoverImagePath != null,
                PlayCount = t.PlayCount,
                LikeCount = t.Likes.Count()
            })
            .ToListAsync();

        // The artist chose to hide play counts: remove them here, not only in the view.
        if (profile is { ShowPlays: false })
        {
            foreach (var t in tracks) t.PlayCount = 0;
        }

        var vm = new ArtistViewModel
        {
            Id = artist.Id,
            Name = artist.FullName ?? string.Empty,
            College = profile?.College,
            IsMe = artist.Id == me,
            Profile = profile,
            Tracks = tracks,
            TotalPlays = tracks.Sum(t => t.PlayCount),
            TotalLikes = tracks.Sum(t => t.LikeCount)
        };

        return View(vm);
    }
}