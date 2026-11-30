using System.Data;
using IskolarTunes.Data;
using IskolarTunes.Models;
using IskolarTunes.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskolarTunes.Controllers;

[Authorize(Roles = RoleNames.Admin)]
[Route("admin")]
public sealed class AdminController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminController(ApplicationDbContext db) => _db = db;

    [HttpGet("artists")]
    public async Task<IActionResult> Artists()
    {
        var artists = await _db.ArtistProfiles.AsNoTracking()
            .Where(profile => profile.Status == ArtistStatus.Pending)
            .OrderBy(profile => profile.CreatedAt)
            .Select(profile => new PendingArtistViewModel
            {
                ProfileId = profile.Id,
                UserId = profile.UserId,
                StageName = profile.StageName,
                Email = profile.User.Email,
                College = profile.User.College,
                CreatedAt = profile.CreatedAt
            })
            .ToListAsync();

        return View(new AdminArtistsViewModel { Artists = artists });
    }

    [HttpPost("approve"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var updated = await _db.ArtistProfiles
            .Where(profile => profile.Id == id && profile.Status == ArtistStatus.Pending)
            .ExecuteUpdateAsync(updates => updates
                .SetProperty(profile => profile.Status, ArtistStatus.Approved)
                .SetProperty(profile => profile.ReviewNote, (string?)null));

        TempData[updated == 1 ? "Success" : "Error"] = updated == 1
            ? "Artist approved. They can now publish tracks."
            : "That pending artist could not be found or has already been reviewed.";
        return RedirectToAction(nameof(Artists));
    }

    [HttpPost("reject"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        var note = reason?.Trim();
        if (string.IsNullOrWhiteSpace(note) || note.Length > 300)
        {
            TempData["Error"] = "Enter a rejection reason up to 300 characters.";
            return RedirectToAction(nameof(Artists));
        }

        var updated = await _db.ArtistProfiles
            .Where(profile => profile.Id == id && profile.Status == ArtistStatus.Pending)
            .ExecuteUpdateAsync(updates => updates
                .SetProperty(profile => profile.Status, ArtistStatus.Rejected)
                .SetProperty(profile => profile.ReviewNote, note));

        TempData[updated == 1 ? "Success" : "Error"] = updated == 1
            ? "Artist application rejected."
            : "That pending artist could not be found or has already been reviewed.";
        return RedirectToAction(nameof(Artists));
    }

    [HttpGet("reports")]
    public async Task<IActionResult> Reports()
    {
        var takedownReports = await _db.TakedownReports.AsNoTracking()
            .Include(report => report.Track)
                .ThenInclude(track => track!.Uploader)
                    .ThenInclude(user => user!.ArtistProfile)
            .Include(report => report.Reporter)
            .OrderByDescending(report => report.CreatedAt)
            .Take(200)
            .ToListAsync();

        var dedicationReports = await _db.DedicationReports.AsNoTracking()
            .Include(report => report.Dedication)
                .ThenInclude(dedication => dedication!.Track)
            .Include(report => report.Reporter)
            .OrderByDescending(report => report.CreatedAt)
            .Take(200)
            .ToListAsync();

        return View(new AdminReportsViewModel
        {
            TakedownReports = takedownReports,
            DedicationReports = dedicationReports
        });
    }

    [HttpPost("resolvereport"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveReport(string? reportType, int id, string? resolution)
    {
        if (resolution is not ("take-down" or "dismiss"))
        {
            TempData["Error"] = "Choose a valid report action.";
            return RedirectToAction(nameof(Reports));
        }

        var takeDown = resolution == "take-down";
        var status = takeDown ? ModerationReportStatus.ActionTaken : ModerationReportStatus.Dismissed;
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        if (reportType == "track")
        {
            var report = await _db.TakedownReports
                .Include(item => item.Track)
                .SingleOrDefaultAsync(item => item.Id == id);
            if (report == null) return NotFound();
            if (report.Status != ModerationReportStatus.Open)
            {
                TempData["Error"] = "This report has already been resolved.";
                return RedirectToAction(nameof(Reports));
            }
            if (takeDown && report.Track == null)
            {
                TempData["Error"] = "The reported track no longer exists; dismiss this report instead.";
                return RedirectToAction(nameof(Reports));
            }

            if (takeDown) report.Track!.Visibility = TrackVisibility.Draft;
            report.Status = status;
        }
        else if (reportType == "dedication")
        {
            var report = await _db.DedicationReports
                .Include(item => item.Dedication)
                    .ThenInclude(dedication => dedication!.Track)
                .SingleOrDefaultAsync(item => item.Id == id);
            if (report == null) return NotFound();
            if (report.Status != ModerationReportStatus.Open)
            {
                TempData["Error"] = "This report has already been resolved.";
                return RedirectToAction(nameof(Reports));
            }
            if (takeDown && report.Dedication?.Track == null)
            {
                TempData["Error"] = "The dedication's track no longer exists; dismiss this report instead.";
                return RedirectToAction(nameof(Reports));
            }

            if (takeDown) report.Dedication!.Track!.Visibility = TrackVisibility.Draft;
            report.Status = status;
        }
        else
        {
            TempData["Error"] = "Choose a valid report type.";
            return RedirectToAction(nameof(Reports));
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = takeDown
            ? "The track was taken down and the report marked as actioned."
            : "The report was dismissed.";
        return RedirectToAction(nameof(Reports));
    }
}
