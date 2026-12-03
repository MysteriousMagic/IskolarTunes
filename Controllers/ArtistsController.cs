using IskolarTunes.Data;
using IskolarTunes.Services;
using IskolarTunes.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IskolarTunes.Controllers;

[Authorize]
public class ArtistsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ProfileService _profiles;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ArtistAccountService _artistAccounts;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public ArtistsController
    (ApplicationDbContext context, 
        ProfileService profiles,
        UserManager<ApplicationUser> userManager, 
        ArtistAccountService artistAccounts,
        SignInManager<ApplicationUser> signInManager)
    {
        _context = context;
        _profiles = profiles;
        _userManager = userManager;
        _artistAccounts = artistAccounts;
        _signInManager = signInManager;
    }

    [HttpGet("artists/{id}")]
    public async Task<IActionResult> Details(string id)
    {
        var artist = await _context.Users.AsNoTracking()
            .Where(u => u.Id == id && u.ArtistProfile != null
                && u.ArtistProfile.Status == ArtistStatus.Approved)
            .Select(u => new
            {
                u.Id,
                ProfileId = u.ArtistProfile!.Id,
                Name = u.ArtistProfile.StageName,
                HasProfilePhoto = u.ArtistProfile.ProfilePhotoPath != null
            })
            .FirstOrDefaultAsync();

        if (artist == null) return NotFound();

        var me = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var isSavedInLibrary = me.Length > 0 && await _context.LibrarySavedArtists
            .AnyAsync(item => item.UserId == me && item.ArtistProfileId == artist.ProfileId);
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
            Name = artist.Name,
            College = profile?.College,
            HasProfilePhoto = artist.HasProfilePhoto,
            IsMe = artist.Id == me,
            ArtistProfileId = artist.ProfileId,
            IsSavedInLibrary = isSavedInLibrary,
            Profile = profile,
            Tracks = tracks,
            TotalPlays = tracks.Sum(t => t.PlayCount),
            TotalLikes = tracks.Sum(t => t.LikeCount)
        };

        return View(vm);
    }

    [HttpGet("artists/become")]
    public async Task<IActionResult> Become()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var status = await _artistAccounts.GetStatusAsync(user.Id);
        if (status == ArtistStatus.Approved) return LocalRedirect("/studio");
        if (status is ArtistStatus.Pending or ArtistStatus.Deactivated)
            return RedirectToPage("/Account/ArtistPending", new { area = "Identity" });
        if (status != null) return Forbid();

        var collegeChoice = user.College == null
            ? string.Empty
            : Colleges.Choices.Contains(user.College, StringComparer.Ordinal) ? user.College : Colleges.Other;
        ViewBag.Colleges = ArtistCollegeChoices(collegeChoice);
        return View(new ArtistBecomeViewModel
        {
            StageName = user.FullName,
            College = collegeChoice,
            CollegeOther = collegeChoice == Colleges.Other ? user.College : null
        });
    }

    [HttpPost("artists/become"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Become(ArtistBecomeViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var status = await _artistAccounts.GetStatusAsync(user.Id);
        if (status == ArtistStatus.Approved) return LocalRedirect("/studio");
        if (status is ArtistStatus.Pending or ArtistStatus.Deactivated)
            return RedirectToPage("/Account/ArtistPending", new { area = "Identity" });
        if (status != null) return Forbid();

        model.StageName = model.StageName?.Trim() ?? string.Empty;
        model.CollegeOther = model.CollegeOther?.Trim();
        if (!Colleges.ArtistRegistrationChoices.Contains(model.College, StringComparer.Ordinal))
            ModelState.AddModelError(nameof(model.College), "Choose a valid college or department.");
        else if (model.College == Colleges.Other && string.IsNullOrWhiteSpace(model.CollegeOther))
            ModelState.AddModelError(nameof(model.CollegeOther), "Enter the name of your college or department.");
        if (!model.RightsConfirmed)
            ModelState.AddModelError(nameof(model.RightsConfirmed), "Confirm that you own the rights to the music you upload.");

        ViewBag.Colleges = ArtistCollegeChoices(model.College);
        if (!ModelState.IsValid) return View(model);

        await using var transaction = await _context.Database.BeginTransactionAsync();
        var roleResult = await _userManager.AddToRoleAsync(user, RoleNames.Artist);
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync();
            foreach (var error in roleResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        var profileResult = await _artistAccounts.CreatePendingProfileAsync(user.Id, model.StageName);
        if (!profileResult.Ok)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(nameof(model.StageName), profileResult.Message!);
            return View(model);
        }

        user.College = model.College switch
        {
            Colleges.None => null,
            Colleges.Other => model.CollegeOther,
            _ => model.College
        };
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            await transaction.RollbackAsync();
            foreach (var error in updateResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await transaction.CommitAsync();
        await _signInManager.RefreshSignInAsync(user);   // puts the Artist role into the cookie
        return RedirectToPage("/Account/ArtistPending", new { area = "Identity" });
    }

    private static IReadOnlyList<SelectListItem> ArtistCollegeChoices(string? selected = null) =>
        new[] { new SelectListItem("Select your college or department", string.Empty, string.IsNullOrEmpty(selected)) }
            .Concat(Colleges.ArtistRegistrationChoices.Select(college =>
                new SelectListItem(college, college, college == selected)))
            .ToArray();
}