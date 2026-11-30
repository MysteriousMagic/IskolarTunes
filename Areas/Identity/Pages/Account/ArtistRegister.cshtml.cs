using System.ComponentModel.DataAnnotations;
using IskolarTunes.Data;
using IskolarTunes.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace IskolarTunes.Areas.Identity.Pages.Account;

public class ArtistRegisterModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ArtistAccountService _artists;
    private readonly ILogger<ArtistRegisterModel> _logger;

    public ArtistRegisterModel(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ArtistAccountService artists,
        ILogger<ArtistRegisterModel> logger)
    {
        _db = db;
        _userManager = userManager;
        _signInManager = signInManager;
        _artists = artists;
        _logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<SelectListItem> Colleges { get; private set; } = Array.Empty<SelectListItem>();

    public class InputModel
    {
        [Required, StringLength(60)]
        public string StageName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(100, MinimumLength = 10)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare(nameof(Password))]
        public string? ConfirmPassword { get; set; }

        [Required, StringLength(10)]
        public string College { get; set; } = string.Empty;

        public bool RightsConfirmed { get; set; }
    }

    public void OnGet() => PopulateColleges();

    public async Task<IActionResult> OnPostAsync()
    {
        PopulateColleges();
        Input.StageName = Input.StageName?.Trim() ?? string.Empty;
        if (!Colleges.Any(item => item.Value == Input.College))
            ModelState.AddModelError(nameof(Input.College), "Choose a valid college.");
        if (!Input.RightsConfirmed)
            ModelState.AddModelError(nameof(Input.RightsConfirmed), "Confirm that you own the rights to the music you upload.");

        if (!ModelState.IsValid) return Page();

        await using var transaction = await _db.Database.BeginTransactionAsync();
        var user = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            FullName = Input.StageName,
            College = Input.College
        };
        var createResult = await _userManager.CreateAsync(user, Input.Password);
        if (!createResult.Succeeded)
        {
            AddErrors(createResult);
            return Page();
        }

        foreach (var role in new[] { RoleNames.Listener, RoleNames.Artist })
        {
            var roleResult = await _userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
            {
                AddErrors(roleResult);
                await transaction.RollbackAsync();
                return Page();
            }
        }

        var profileResult = await _artists.CreatePendingProfileAsync(user.Id, Input.StageName);
        if (!profileResult.Ok)
        {
            ModelState.AddModelError(nameof(Input.StageName), profileResult.Message!);
            await transaction.RollbackAsync();
            return Page();
        }

        await transaction.CommitAsync();
        _logger.LogInformation("Created a new pending artist account with user ID {UserId}.", user.Id);
        await _signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToPage("./ArtistPending");
    }

    private void PopulateColleges() => Colleges = IskolarTunes.Models.Colleges.Choices
        .Select(college => new SelectListItem(college, college))
        .ToArray();

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }
}
